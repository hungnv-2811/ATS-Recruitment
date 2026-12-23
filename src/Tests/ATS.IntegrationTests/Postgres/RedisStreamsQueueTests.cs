using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Ports;
using ATS.AiScreening.Infrastructure.Queue;
using StackExchange.Redis;
using Xunit;

namespace ATS.IntegrationTests.Postgres;

/// <summary>
/// NFR-08 / QĐ-D7 tren Redis THAT: Worker chet giua chung khong lam mat viec. Bat bang bien moi truong
/// <c>ATS_TEST_REDIS</c> (vd <c>localhost:16380</c>); khong co bien thi tra ve som. Moi test mot stream rieng.
/// </summary>
[Trait("Category", "Redis")]
public sealed class RedisStreamsQueueTests : IAsyncLifetime
{
    private static readonly string? Connection = Environment.GetEnvironmentVariable("ATS_TEST_REDIS");
    private readonly string _stream = $"ats:test:{Guid.NewGuid():N}";

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (!string.IsNullOrWhiteSpace(Connection))
        {
            await using var redis = await ConnectionMultiplexer.ConnectAsync(Connection);
            await redis.GetDatabase().KeyDeleteAsync(_stream);
        }
    }

    private RedisScreeningQueue Worker(int reclaimMs = 300) => new(Connection!, TimeSpan.FromMilliseconds(reclaimMs), _stream);

    [Fact]
    public async Task Viec_chua_xac_nhan_duoc_giao_lai_cho_worker_khac_va_tang_so_lan()
    {
        if (string.IsNullOrWhiteSpace(Connection))
        {
            return;
        }

        const int reclaimMs = 3000; // du rong: may CI ban khong lam worker thu hai den qua han
        var task = new ScreeningTask(Guid.NewGuid(), Guid.NewGuid());
        await using (var dead = Worker(reclaimMs))
        {
            await dead.EnqueueAsync(task);
            Assert.Equal(1, (await dead.ReceiveAsync())!.Attempt);
        } // "chet" truoc khi Ack

        await using var alive = Worker(reclaimMs);
        Assert.Null(await alive.ReceiveAsync()); // chua qua han: co the Worker kia van dang lam

        await Task.Delay(reclaimMs + 200);
        var again = await alive.ReceiveAsync();
        Assert.Equal(task, again!.Task);
        Assert.Equal(2, again.Attempt);

        await alive.AckAsync(again);
        await Task.Delay(reclaimMs + 200);
        Assert.Null(await alive.ReceiveAsync());
    }

    [Fact]
    public async Task Nhieu_worker_va_mot_worker_chet_giua_chung_khong_mat_viec_nao()
    {
        if (string.IsNullOrWhiteSpace(Connection))
        {
            return;
        }

        var tasks = Enumerable.Range(0, 100).Select(_ => new ScreeningTask(Guid.NewGuid(), Guid.Empty)).ToList();
        await using var api = Worker();
        foreach (var task in tasks)
        {
            await api.EnqueueAsync(task);
        }

        // Worker 1 om 10 viec roi chet, khong xac nhan viec nao.
        await using (var dead = Worker())
        {
            for (var i = 0; i < 10; i++)
            {
                Assert.NotNull(await dead.ReceiveAsync());
            }
        }

        async Task<List<ScreeningTask>> RunAsync()
        {
            await using var worker = Worker();
            var done = new List<ScreeningTask>();
            for (var idle = 0; idle < 8;)
            {
                if (await worker.ReceiveAsync() is not { } delivery)
                {
                    idle++;
                    await Task.Delay(100);
                    continue;
                }

                idle = 0;
                done.Add(delivery.Task);
                await worker.AckAsync(delivery);
            }

            return done;
        }

        var results = await Task.WhenAll(RunAsync(), RunAsync(), RunAsync());

        Assert.Equal(tasks.ToHashSet(), results.SelectMany(r => r).ToHashSet());
        await using var redis = await ConnectionMultiplexer.ConnectAsync(Connection);
        Assert.Equal(0, await redis.GetDatabase().StreamLengthAsync(_stream));
    }
}
