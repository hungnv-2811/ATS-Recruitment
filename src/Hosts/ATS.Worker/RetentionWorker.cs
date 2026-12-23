using ATS.Recruitment.Application.Contracts;
using Microsoft.Extensions.Options;

namespace ATS.Worker;

/// <summary>Cau hinh muc <c>Retention</c> phan hen gio (thoi han nam o RecruitmentModule).</summary>
public sealed class RetentionWorkerOptions
{
    public const string SectionName = "Retention";

    /// <summary>Cong tac job tu chay (<c>Retention:Enabled</c>). Mac dinh TAT: an danh khong hoan tac duoc.</summary>
    public bool Enabled { get; set; }

    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(24);
}

/// <summary>
/// UC-13: moi ngay an danh cac ho so Tu choi het thoi han luu tru (FR-21). Chi chay khi duoc bat; khi bat thi
/// chay ngay luc Worker khoi dong roi lap lai: Worker tat may ngay thi lan khoi dong sau bu lai, khong can lich ngoai.
/// </summary>
public sealed class RetentionWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RetentionWorker> _logger;
    private readonly TimeSpan _interval;
    private readonly bool _enabled;

    public RetentionWorker(IServiceScopeFactory scopeFactory, IOptions<RetentionWorkerOptions> options, ILogger<RetentionWorker> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _scopeFactory = scopeFactory;
        _logger = logger;
        _interval = options.Value.Interval > TimeSpan.Zero ? options.Value.Interval : TimeSpan.FromHours(24);
        _enabled = options.Value.Enabled;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_enabled)
        {
            _logger.LogInformation("UC-13: job luu tru dang TAT (Retention:Enabled = false), khong sua du lieu nao.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = _interval;
            try
            {
                var scope = _scopeFactory.CreateAsyncScope();
                await using (scope.ConfigureAwait(false))
                {
                    var result = await scope.ServiceProvider.GetRequiredService<IRetentionService>()
                        .AnonymizeExpiredAsync(stoppingToken)
                        .ConfigureAwait(false);
                    _logger.LogInformation(
                        "UC-13: da an danh {ApplicationCount} ho so het han, xoa noi dung {CvCount} CV.",
                        result.ApplicationCount, result.CvCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // Hay gap luc khoi dong: Worker len truoc khi API ap xong migration. Thu lai sau mot phut.
                delay = _interval < TimeSpan.FromMinutes(1) ? _interval : TimeSpan.FromMinutes(1);
                _logger.LogError(ex, "UC-13: loi khi an danh ho so het han. Thu lai sau {Delay}.", delay);
            }

            try
            {
                await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
