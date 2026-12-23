using ATS.AiScreening.Application;
using ATS.AiScreening.Application.Contracts;
using ATS.AiScreening.Application.Handlers;
using ATS.AiScreening.Application.Scoring;
using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Entities;
using ATS.AiScreening.Domain.Ports;
using ATS.AiScreening.Domain.Services;
using ATS.AiScreening.Infrastructure.Persistence;
using ATS.AiScreening.Infrastructure.Scoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ATS.AiScreening.Tests;

/// <summary>FR-19, FR-22, NFR-12, QĐ-D5, QĐ-D6: moi diem truy duoc lan cham sinh ra no.</summary>
public sealed class ScoringLogTests
{
    private readonly FakeRecruitmentReader _recruitment = new();
    private readonly InMemoryScoreRepository _scores = new();
    private readonly InMemoryJobRepository _jobs = new();
    private readonly InMemoryCacheRepository _cache = new();
    private readonly InMemoryScoringLog _log = new();
    private readonly Guid _candidate = Guid.NewGuid();

    private CachedScoringService Scoring(IAiScoringService adapter)
        => new(adapter, _cache, new AiScreeningOptions(), NullLogger<CachedScoringService>.Instance);

    private PreviewScoreHandler Preview(IAiScoringService adapter)
        => new(_recruitment, new SimpleAnonymizer(), Scoring(adapter), new CountingQuota(), _scores, _log, TimeProvider.System);

    private ProcessScreeningHandler Worker(IAiScoringService adapter)
        => new(_recruitment, new SimpleAnonymizer(), Scoring(adapter), _scores, _jobs, _log, TimeProvider.System, NullLogger<ProcessScreeningHandler>.Instance);

    [Fact]
    public async Task Xem_truoc_hai_lan_ghi_hai_dong_lan_sau_la_trung_cache()
    {
        var cv = _recruitment.AddCv(_candidate, "4 năm kinh nghiệm C#. Email: bi.mat@example.com");
        var job = _recruitment.AddJob(Guid.NewGuid());
        var handler = Preview(StubScoring.Returning(AdapterNames.OpenAi, 81));

        await handler.HandleAsync(_candidate, new ScorePreviewRequest(cv.CvId, job.JobId));
        await handler.HandleAsync(_candidate, new ScorePreviewRequest(cv.CvId, job.JobId));

        Assert.Equal(2, _log.Rows.Count);
        Assert.Equal([false, true], _log.Rows.Select(r => r.CacheHit));
        Assert.All(_log.Rows, r =>
        {
            Assert.Equal(ScoringKind.Preview, r.Kind);
            Assert.Equal(_candidate, r.UserId);
            Assert.Equal(cv.CvId, r.CvId);
            Assert.Equal(job.JobId, r.JobId);
            Assert.Equal(81, r.Score);
            Assert.Equal(AdapterNames.OpenAi, r.AdapterUsed);
            Assert.False(string.IsNullOrEmpty(r.PromptVersion));
            Assert.Equal(64, r.CvHash.Length);
            Assert.False(r.AppliedToApplication);
        });
    }

    [Fact]
    public async Task Lo_sang_loc_ghi_HR_da_chay_lo_va_don()
    {
        var job = _recruitment.AddJob(Guid.NewGuid());
        var applicationId = _recruitment.AddApplication(job, _recruitment.AddCv(_candidate));
        var batch = ScreeningJob.Start(job.JobId, job.HrOwnerUserId, 1, DateTimeOffset.UtcNow);
        _jobs.Rows[batch.Id] = batch;

        await Worker(StubScoring.Returning(AdapterNames.OpenAi, 70)).HandleAsync(new ScreeningTask(applicationId, batch.Id));

        var row = Assert.Single(_log.Rows);
        Assert.Equal(ScoringKind.Batch, row.Kind);
        Assert.Equal(job.HrOwnerUserId, row.UserId);
        Assert.Equal(applicationId, row.ApplicationId);
        Assert.Equal(batch.Id, row.ScreeningJobId);
        Assert.True(row.AppliedToApplication);
        Assert.Null(row.PreviousScore);
    }

    [Fact]
    public async Task Xem_truoc_ra_diem_AI_thi_nang_luon_diem_tam_thoi_cua_don_va_ghi_dau_vet()
    {
        var job = _recruitment.AddJob(Guid.NewGuid());
        var cv = _recruitment.AddCv(_candidate);
        var applicationId = _recruitment.AddApplication(job, cv);
        await Worker(StubScoring.Returning(AdapterNames.Keyword, 40)).HandleAsync(new ScreeningTask(applicationId, Guid.Empty));

        await Preview(StubScoring.Returning(AdapterNames.OpenAi, 82)).HandleAsync(_candidate, new ScorePreviewRequest(cv.CvId, job.JobId));

        var official = _scores.Rows[applicationId];
        Assert.Equal(82, official.Score);
        Assert.False(official.IsProvisional);
        var change = _log.Rows[^1];
        Assert.True(change.AppliedToApplication);
        Assert.Equal((40, AdapterNames.Keyword), (change.PreviousScore, change.PreviousAdapterUsed));
    }

    [Fact]
    public async Task Tang_thap_khong_ha_diem_AI_cung_dau_vao_nhung_JD_doi_thi_diem_cu_het_hieu_luc()
    {
        var job = _recruitment.AddJob(Guid.NewGuid());
        var applicationId = _recruitment.AddApplication(job, _recruitment.AddCv(_candidate));
        await Worker(StubScoring.Returning(AdapterNames.OpenAi, 82)).HandleAsync(new ScreeningTask(applicationId, Guid.Empty));
        _cache.Clear(); // gia lap doi phien ban prompt: cache cu khong con trung

        await Worker(StubScoring.Returning(AdapterNames.Keyword, 30)).HandleAsync(new ScreeningTask(applicationId, Guid.Empty));
        Assert.Equal((82, AdapterNames.OpenAi), (_scores.Rows[applicationId].Score, _scores.Rows[applicationId].AdapterUsed));
        Assert.Equal(2, _log.Rows.Count);
        Assert.False(_log.Rows[1].AppliedToApplication);

        _recruitment.Jobs[job.JobId] = job with { Requirements = "Java, Oracle" };
        await Worker(StubScoring.Returning(AdapterNames.Keyword, 30)).HandleAsync(new ScreeningTask(applicationId, Guid.Empty));
        Assert.Equal((30, AdapterNames.Keyword), (_scores.Rows[applicationId].Score, _scores.Rows[applicationId].AdapterUsed));
    }

    [Fact]
    public async Task Diem_ngu_nghia_khong_vao_cache_de_lan_sau_con_len_duoc_tang_AI()
    {
        var cv = _recruitment.AddCv(_candidate);
        var job = _recruitment.AddJob(Guid.NewGuid());
        var request = new ScorePreviewRequest(cv.CvId, job.JobId);

        await Preview(StubScoring.Returning(AdapterNames.Embedding, 50)).HandleAsync(_candidate, request);
        var second = await Preview(StubScoring.Returning(AdapterNames.OpenAi, 77)).HandleAsync(_candidate, request);

        Assert.False(second.Value.CacheHit);
        Assert.Equal(AdapterNames.OpenAi, second.Value.AdapterUsed);
    }

    [Fact]
    public async Task Xoa_tai_khoan_an_danh_nhat_ky_nhung_giu_dong_va_giu_id_HR()
    {
        using var db = Db.Create();
        var repo = new EfScoringLogRepository(db, TimeProvider.System);
        var (hr, cvId, jobId) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var result = new ScreeningResult(new Score(60), "s", [], [], AdapterNames.Fake);
        ScoringLogEntry Entry(ScoringKind kind, Guid user, Guid cv)
            => ScoringLogEntry.Create(new ScoringContext(kind, user, jobId, cv, new string('a', 64)), result, false, "m", "p", DateTimeOffset.UtcNow);
        repo.Add(Entry(ScoringKind.Preview, _candidate, cvId));
        repo.Add(Entry(ScoringKind.Batch, hr, cvId));
        repo.Add(Entry(ScoringKind.Preview, Guid.NewGuid(), Guid.NewGuid())); // nguoi khac
        await repo.SaveAsync();

        await repo.AnonymizeForCandidateAsync(_candidate, [cvId]);
        await repo.SaveAsync();

        var rows = await db.Set<ScoringLogEntry>().AsNoTracking().ToListAsync();
        Assert.Equal(3, rows.Count);
        Assert.Equal(2, rows.Count(r => r.AnonymizedAt is not null && r.CvId is null && r.JobId == jobId && r.Score == 60));
        Assert.Equal(hr, rows.Single(r => r.Kind == ScoringKind.Batch).UserId);
        Assert.DoesNotContain(rows, r => r.UserId == _candidate);
        Assert.Single(rows, r => r.AnonymizedAt is null);
    }
}

/// <summary>NFR-07 / S5: OpenAI treo thi chi vai CV dau phai cho, phan con lai cua lo di thang tang Tu khoa.</summary>
public sealed class CircuitBreakerTests
{
    private readonly ManualClock _clock = new();

    [Fact]
    public async Task Sau_ba_loi_lien_tiep_bo_qua_tang_AI_het_thoi_gian_thi_tham_lai()
    {
        var healthy = false;
        var tier = new StubScoring(_ => healthy
            ? Task.FromResult(new ScreeningResult(new Score(80), "ai", [], [], AdapterNames.OpenAi))
            : Task.FromException<ScreeningResult>(new InvalidOperationException("treo")));
        var pipeline = new AiScoringPipeline(
            [tier], StubScoring.Returning(AdapterNames.Keyword), TimeSpan.FromSeconds(30),
            NullLogger<AiScoringPipeline>.Instance, breakerFailures: 3, TimeSpan.FromSeconds(60), _clock);
        var cv = await Cv.AnonAsync("C#");

        for (var i = 0; i < 100; i++)
        {
            Assert.Equal(AdapterNames.Keyword, (await pipeline.ScoreAsync(cv, Cv.Jd())).AdapterUsed);
        }

        Assert.Equal(3, tier.Calls);

        healthy = true;
        _clock.Now += TimeSpan.FromSeconds(61);
        Assert.Equal(AdapterNames.OpenAi, (await pipeline.ScoreAsync(cv, Cv.Jd())).AdapterUsed);
        Assert.Equal(AdapterNames.OpenAi, (await pipeline.ScoreAsync(cv, Cv.Jd())).AdapterUsed);
    }

    [Fact]
    public async Task OpenAI_treo_that_thi_lo_100_CV_chi_cho_ba_lan_ngan_sach()
    {
        var tier = StubScoring.Hanging();
        var budget = TimeSpan.FromMilliseconds(100);
        var pipeline = new AiScoringPipeline([tier], StubScoring.Returning(AdapterNames.Keyword), budget, NullLogger<AiScoringPipeline>.Instance);
        var cv = await Cv.AnonAsync("C#");

        for (var i = 0; i < 100; i++)
        {
            await pipeline.ScoreAsync(cv, Cv.Jd());
        }

        Assert.Equal(AiScoringPipeline.DefaultBreakerFailures, tier.Calls);
    }

    [Fact]
    public void Tham_loi_thi_mo_tiep_va_moi_luc_chi_mot_yeu_cau_tham()
    {
        var breaker = new CircuitBreaker(1, TimeSpan.FromSeconds(60), _clock);
        Assert.True(breaker.TryEnter());
        Assert.True(breaker.Failed());
        Assert.False(breaker.TryEnter());

        _clock.Now += TimeSpan.FromSeconds(60);
        Assert.True(breaker.TryEnter());
        Assert.False(breaker.TryEnter());
        Assert.False(breaker.Failed());
        Assert.False(breaker.TryEnter());

        _clock.Now += TimeSpan.FromSeconds(60);
        Assert.True(breaker.TryEnter());
        breaker.Abandoned(); // nguoi goi huy: nhuong luot tham cho yeu cau sau
        Assert.True(breaker.TryEnter());
        breaker.Succeeded();
        Assert.True(breaker.TryEnter());
        Assert.True(breaker.TryEnter());
    }
}
