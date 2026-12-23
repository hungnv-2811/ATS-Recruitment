using System.Diagnostics;
using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Ports;
using ATS.AiScreening.Domain.Services;
using Microsoft.Extensions.Logging;

namespace ATS.AiScreening.Application.Scoring;

/// <summary>Ket qua mot lan cham: diem + co trung cache khong + dong cache nao (cho ai_scores.cache_id).</summary>
public sealed record ScoringOutcome(ScreeningResult Result, bool CacheHit, Guid? CacheId, string ModelVersion, string PromptVersion);

/// <summary>
/// Buoc [3]–[5a] cua pipeline (ai-integration.md muc 1): tinh CacheKey → tra cache → goi
/// <see cref="IAiScoringService"/> → ghi cache. Dung chung cho preview (API) va sang loc lo (Worker).
/// </summary>
/// <remarks>
/// Tach "tra cache" va "cham + ghi cache" thanh hai buoc de preview chen viec TRU LUOT vao giua:
/// trung cache thi khong ton tien nen khong tru luot (RB2).
/// CHI ghi cache diem tang AI. Diem Tu khoa va Ngu nghia la TAM THOI (QĐ-C2): cache lai thi moi lan cham
/// sau deu trung cache va diem khong bao gio duoc nang len tang AI (trai QĐ-D5).
/// </remarks>
public sealed partial class CachedScoringService
{
    private readonly IAiScoringService _scoring;
    private readonly IAiScoreCacheRepository _cache;
    private readonly AiScreeningOptions _options;
    private readonly ILogger<CachedScoringService> _logger;

    public CachedScoringService(
        IAiScoringService scoring,
        IAiScoreCacheRepository cache,
        AiScreeningOptions options,
        ILogger<CachedScoringService> logger)
    {
        _scoring = scoring;
        _cache = cache;
        _options = options;
        _logger = logger;
    }

    public CacheKey KeyFor(AnonymizedCv cv, JobRequirement jd)
    {
        ArgumentNullException.ThrowIfNull(cv);
        ArgumentNullException.ThrowIfNull(jd);
        return CacheKey.From(cv.Text, JobRequirementParser.ToCacheText(jd), _options.ModelVersion, _options.PromptVersion);
    }

    /// <summary>Ma bam CV da an danh — ghi vao nhat ky cham (FR-19). Khong phai ma bam cua file goc.</summary>
    public static string CvHash(AnonymizedCv cv)
    {
        ArgumentNullException.ThrowIfNull(cv);
        return CacheKey.From(cv.Text, string.Empty, "cv", "v1").Value;
    }

    /// <summary>Ma bam dau vao (CV + JD), KHONG gom mo hinh va prompt — de so hai lan cham co cung dau vao khong.</summary>
    public static string InputHash(AnonymizedCv cv, JobRequirement jd)
    {
        ArgumentNullException.ThrowIfNull(cv);
        ArgumentNullException.ThrowIfNull(jd);
        return CacheKey.From(cv.Text, JobRequirementParser.ToCacheText(jd), "input", "v1").Value;
    }

    /// <summary>Tra cache; trung thi kho tang hit_count. Khong goi AI.</summary>
    public async Task<ScoringOutcome?> TryGetCachedAsync(CacheKey key, CancellationToken ct = default)
    {
        var cached = await _cache.GetAsync(key, ct).ConfigureAwait(false);
        if (cached is null || ScoreTier.IsProvisional(cached.AdapterUsed))
        {
            // Dong Ngu nghia cu (ghi truoc khi doi quy tac): coi nhu truot de lan nay co co hoi len tang AI.
            return null;
        }

        var cacheId = await _cache.FindIdAsync(key, ct).ConfigureAwait(false);
        LogScoring(_logger, true, cached.AdapterUsed, 0, cached.Score.Value, key.Value, cached.ModelVersion, cached.PromptVersion);

        var result = new ScreeningResult(cached.Score, cached.Summary, cached.Strengths, cached.Gaps, cached.AdapterUsed)
        {
            Requirements = cached.Requirements,
        };
        return new ScoringOutcome(result, CacheHit: true, cacheId, cached.ModelVersion, cached.PromptVersion);
    }

    /// <summary>Goi pipeline AI (co fallback) roi ghi cache neu la diem tang AI.</summary>
    public async Task<ScoringOutcome> ScoreAndCacheAsync(CacheKey key, AnonymizedCv cv, JobRequirement jd, CancellationToken ct = default)
    {
        var watch = Stopwatch.StartNew();
        var result = await _scoring.ScoreAsync(cv, jd, ct).ConfigureAwait(false);
        watch.Stop();

        if (result.Requirements.Count == 0)
        {
            // Chi tang OpenAI tu doi chieu; cac tang khac dung so khop tu khoa.
            result = result with { Requirements = RequirementMatcher.Match(cv, jd) };
        }

        LogScoring(_logger, false, result.AdapterUsed, watch.ElapsedMilliseconds, result.Score.Value, key.Value, _options.ModelVersion, _options.PromptVersion);

        Guid? cacheId = null;
        if (ScoreTier.Rank(result.AdapterUsed) == ScoreTier.Ai)
        {
            await _cache.SaveAsync(key, result, _options.ModelVersion, _options.PromptVersion, ct).ConfigureAwait(false);
            cacheId = await _cache.FindIdAsync(key, ct).ConfigureAwait(false);
        }

        return new ScoringOutcome(result, CacheHit: false, cacheId, _options.ModelVersion, _options.PromptVersion);
    }

    /// <summary>Tra cache truoc, truot thi cham — dung khi khong can tru luot giua chung (Worker).</summary>
    public async Task<ScoringOutcome> ScoreAsync(AnonymizedCv cv, JobRequirement jd, CancellationToken ct = default)
    {
        var key = KeyFor(cv, jd);
        return await TryGetCachedAsync(key, ct).ConfigureAwait(false)
               ?? await ScoreAndCacheAsync(key, cv, jd, ct).ConfigureAwait(false);
    }

    // Log moi lan cham (ai-integration.md muc 7) — TUYET DOI khong log noi dung CV.
    [LoggerMessage(
        EventId = 4100,
        Level = LogLevel.Information,
        Message = "ai.scoring cache_hit={CacheHit} adapter={Adapter} duration_ms={DurationMs} score={Score} cache_key={CacheKey} model={Model} prompt_version={PromptVersion}")]
    private static partial void LogScoring(ILogger logger, bool cacheHit, string adapter, long durationMs, int score, string cacheKey, string model, string promptVersion);
}
