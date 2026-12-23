using ATS.Recruitment.Application.Services;
using ATS.Recruitment.Domain;
using Microsoft.Extensions.Options;

namespace ATS.Worker;

/// <summary>Cau hinh muc <c>Retention</c> (UC-13).</summary>
public sealed class RetentionWorkerOptions
{
    public const string SectionName = "Retention";

    /// <summary>
    /// "Off" (mac dinh) | "DryRun" (chi dem) | "Delete" (an danh va xoa file, KHONG hoan tac duoc).
    /// Gia tri khac coi nhu Off.
    /// </summary>
    public string Mode { get; set; } = "Off";

    public int RejectedRetentionDays { get; set; } = RetentionPolicy.Default.RejectedRetentionDays;

    public int ConsentRetentionMonths { get; set; } = RetentionPolicy.Default.ConsentRetentionMonths;
}

/// <summary>UC-13: chay luc khoi dong roi moi 24 gio. Mac dinh TAT; log chi co so luong.</summary>
public sealed partial class RetentionWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RetentionWorker> _logger;
    private readonly RetentionWorkerOptions _options;

    public RetentionWorker(
        IServiceScopeFactory scopeFactory, IOptions<RetentionWorkerOptions> options, ILogger<RetentionWorker> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
    }

    /// <summary>Mot lan chay. <c>null</c> = dang tat, khong doc gi ca.</summary>
    public async Task<RetentionResult?> RunOnceAsync(CancellationToken ct)
    {
        var delete = string.Equals(_options.Mode, "Delete", StringComparison.OrdinalIgnoreCase);
        if (!delete && !string.Equals(_options.Mode, "DryRun", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        // Cau hinh am hoac 0 ngay se xoa ngay luc vua tu choi — coi la go nham.
        if (_options.RejectedRetentionDays < 1 || _options.ConsentRetentionMonths < 1)
        {
            throw new InvalidOperationException("Retention: thoi han phai tu 1 tro len.");
        }

        var scope = _scopeFactory.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var result = await scope.ServiceProvider.GetRequiredService<RetentionService>()
                .RunAsync(
                    new RetentionPolicy(_options.RejectedRetentionDays, _options.ConsentRetentionMonths),
                    dryRun: !delete,
                    ct)
                .ConfigureAwait(false);
            LogResult(_logger, result.DryRun, result.Applications, result.Cvs, result.SkippedMissingFile);
            return result;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogMode(_logger, _options.Mode, _options.RejectedRetentionDays, _options.ConsentRetentionMonths);
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = Interval;
            try
            {
                if (await RunOnceAsync(stoppingToken).ConfigureAwait(false) is null)
                {
                    return;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Loi khi xu ly ho so het han luu tru. Se thu lai.");
                delay = RetryDelay;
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

    [LoggerMessage(EventId = 4200, Level = LogLevel.Information,
        Message = "retention.mode mode={Mode} rejected_days={Days} consent_months={Months}")]
    private static partial void LogMode(ILogger logger, string mode, int days, int months);

    [LoggerMessage(EventId = 4201, Level = LogLevel.Information,
        Message = "retention.run dry_run={DryRun} applications={Applications} cvs={Cvs} skipped_missing_file={Skipped}")]
    private static partial void LogResult(ILogger logger, bool dryRun, int applications, int cvs, int skipped);
}
