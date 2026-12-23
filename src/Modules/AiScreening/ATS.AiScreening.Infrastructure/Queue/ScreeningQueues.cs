using System.Globalization;
using System.Text.Json;
using System.Threading.Channels;
using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Ports;
using StackExchange.Redis;

namespace ATS.AiScreening.Infrastructure.Queue;

/// <summary>
/// Hang doi sang loc tren Redis STREAMS + consumer group (ADR-2, QĐ-D7).
/// </summary>
/// <remarks>
/// <para>
/// <c>XADD</c> xep viec, <c>XREADGROUP</c> lay viec, <c>XACK</c> + <c>XDEL</c> khi xong. Viec da lay ma
/// chua xac nhan nam trong danh sach cho (PEL); qua <c>reclaimAfter</c> (mac dinh 120 giay) thi Worker
/// bat ky lay lai bang <c>XAUTOCLAIM</c>. Ban cu dung <c>RPOP</c>: Worker chet la mat viec (TN-Q1).
/// </para>
/// <para>
/// Ket noi LUOI: khong mo socket luc khoi dong. <c>AbortOnConnectFail=false</c>: Redis chet roi song lai
/// thi multiplexer tu noi lai. Khong dung <c>BLOCK</c>: StackExchange.Redis don kenh tren mot ket noi nen
/// khong ho tro lenh chan; Worker tu nghi giua cac lan hang doi rong.
/// </para>
/// </remarks>
public sealed class RedisScreeningQueue : IScreeningQueue, IAsyncDisposable, IDisposable
{
    public const string StreamKey = "ats:aiscreening:stream";
    public const string Group = "workers";

    public static readonly TimeSpan DefaultReclaimAfter = TimeSpan.FromSeconds(120);

    private const string TaskField = "task";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ConfigurationOptions _options;
    private readonly TimeSpan _reclaimAfter;
    private readonly RedisKey _streamKey;
    private readonly string _consumer = $"{Environment.MachineName}-{Guid.NewGuid():N}";
    private readonly SemaphoreSlim _connectGate = new(1, 1);
    private ConnectionMultiplexer? _connection;
    private bool _groupReady;

    /// <param name="connectionString">Chuoi ket noi Redis.</param>
    /// <param name="reclaimAfter">Viec chua xac nhan qua lau hon muc nay thi duoc giao lai.</param>
    /// <param name="streamKey">Doi khoa de test chay tren stream rieng.</param>
    public RedisScreeningQueue(string connectionString, TimeSpan? reclaimAfter = null, string streamKey = StreamKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _options = ConfigurationOptions.Parse(connectionString);
        _options.AbortOnConnectFail = false;
        _reclaimAfter = reclaimAfter ?? DefaultReclaimAfter;
        _streamKey = streamKey;
    }

    public async Task EnqueueAsync(ScreeningTask task, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(task);
        var db = await GetDatabaseAsync(ct).ConfigureAwait(false);
        await db.StreamAddAsync(_streamKey, TaskField, JsonSerializer.Serialize(task, Json)).ConfigureAwait(false);
    }

    public async Task<ScreeningDelivery?> ReceiveAsync(CancellationToken ct = default)
    {
        var db = await GetDatabaseAsync(ct).ConfigureAwait(false);
        try
        {
            await EnsureGroupAsync(db).ConfigureAwait(false);
            return await ReclaimAsync(db).ConfigureAwait(false) ?? await ReadNewAsync(db).ConfigureAwait(false);
        }
        catch (RedisServerException ex) when (ex.Message.StartsWith("NOGROUP", StringComparison.Ordinal))
        {
            // Redis bi xoa sach (FLUSHALL, mat volume) sau khi ta da tao group: tao lai o lan goi sau.
            _groupReady = false;
            return null;
        }
    }

    public async Task AckAsync(ScreeningDelivery delivery, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(delivery);
        var db = await GetDatabaseAsync(ct).ConfigureAwait(false);
        await db.StreamAcknowledgeAsync(_streamKey, Group, delivery.Receipt).ConfigureAwait(false);

        // Xoa luon entry da xong: XLEN = so viec con lai, stream khong phinh mai trong Redis.
        await db.StreamDeleteAsync(_streamKey, [delivery.Receipt]).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync().ConfigureAwait(false);
        }

        _connectGate.Dispose();
    }

    public void Dispose()
    {
        _connection?.Dispose();
        _connectGate.Dispose();
    }

    private async Task<ScreeningDelivery?> ReclaimAsync(IDatabase db)
    {
        var claimed = await db.StreamAutoClaimAsync(
            _streamKey, Group, _consumer, (long)_reclaimAfter.TotalMilliseconds, "0-0", count: 1).ConfigureAwait(false);
        if (claimed.ClaimedEntries.Length == 0)
        {
            return null;
        }

        var entry = claimed.ClaimedEntries[0];
        var pending = await db.StreamPendingMessagesAsync(
            _streamKey, Group, count: 1, _consumer, minId: entry.Id, maxId: entry.Id).ConfigureAwait(false);
        return await ToDeliveryAsync(db, entry, pending.Length == 0 ? 2 : pending[0].DeliveryCount).ConfigureAwait(false);
    }

    private async Task<ScreeningDelivery?> ReadNewAsync(IDatabase db)
    {
        var entries = await db.StreamReadGroupAsync(_streamKey, Group, _consumer, ">", count: 1).ConfigureAwait(false);
        return entries.Length == 0 ? null : await ToDeliveryAsync(db, entries[0], attempt: 1).ConfigureAwait(false);
    }

    private async Task<ScreeningDelivery?> ToDeliveryAsync(IDatabase db, StreamEntry entry, int attempt)
    {
        var payload = entry[TaskField];
        ScreeningTask? task = null;
        try
        {
            task = payload.IsNullOrEmpty ? null : JsonSerializer.Deserialize<ScreeningTask>(payload.ToString(), Json);
        }
        catch (JsonException)
        {
            // Entry hong: khong bao gio doc duoc, giao lai cung vo ich.
        }

        var id = entry.Id.ToString();
        if (task is not null)
        {
            return new ScreeningDelivery(task, id, attempt);
        }

        await db.StreamAcknowledgeAsync(_streamKey, Group, id).ConfigureAwait(false);
        await db.StreamDeleteAsync(_streamKey, [id]).ConfigureAwait(false);
        return null;
    }

    private async Task EnsureGroupAsync(IDatabase db)
    {
        if (_groupReady)
        {
            return;
        }

        try
        {
            // Doc tu "0-0": viec xep TRUOC khi group ton tai (API len truoc Worker) van duoc giao.
            await db.StreamCreateConsumerGroupAsync(_streamKey, Group, "0-0", createStream: true).ConfigureAwait(false);
        }
        catch (RedisServerException ex) when (ex.Message.StartsWith("BUSYGROUP", StringComparison.Ordinal))
        {
            // Worker khac da tao.
        }

        _groupReady = true;
    }

    private async Task<IDatabase> GetDatabaseAsync(CancellationToken ct)
    {
        if (_connection is null)
        {
            await _connectGate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                _connection ??= await ConnectionMultiplexer.ConnectAsync(_options).ConfigureAwait(false);
            }
            finally
            {
                _connectGate.Release();
            }
        }

        return _connection.GetDatabase();
    }
}

/// <summary>
/// Hang doi trong bo nho — dung khi <c>Redis:ConnectionString</c> trong (dev mot process, test).
/// </summary>
/// <remarks>
/// CHI song trong mot process: API enqueue vao day thi Worker (process khac) KHONG thay.
/// Muon chay du luong API → Worker thi phai cau hinh Redis (docker compose da co san).
/// Khong giao lai viec: process chet thi ca hang doi mat theo.
/// </remarks>
public sealed class InMemoryScreeningQueue : IScreeningQueue
{
    private readonly Channel<ScreeningTask> _channel = Channel.CreateUnbounded<ScreeningTask>();
    private int _sequence;

    public int Count => _channel.Reader.Count;

    public Task EnqueueAsync(ScreeningTask task, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(task);
        return _channel.Writer.WriteAsync(task, ct).AsTask();
    }

    public Task<ScreeningDelivery?> ReceiveAsync(CancellationToken ct = default)
        => Task.FromResult(_channel.Reader.TryRead(out var task)
            ? new ScreeningDelivery(task, Interlocked.Increment(ref _sequence).ToString(CultureInfo.InvariantCulture), Attempt: 1)
            : null);

    public Task AckAsync(ScreeningDelivery delivery, CancellationToken ct = default) => Task.CompletedTask;
}
