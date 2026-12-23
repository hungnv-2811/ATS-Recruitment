using System.Text.Json;
using ATS.AiScreening.Application;
using ATS.AiScreening.Application.Contracts;
using ATS.AiScreening.Application.Handlers;
using ATS.AiScreening.Application.Scoring;
using ATS.AiScreening.Domain.Ports;
using ATS.AiScreening.Infrastructure.Queue;
using ATS.AiScreening.Infrastructure.Scoring;
using ATS.Recruitment.Application.Ports;
using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Entities;
using ATS.AiScreening.Domain.Services;
using ATS.AiScreening.Infrastructure;
using ATS.AiScreening.Infrastructure.CrossModule;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ATS.AiScreening.Tests;

/// <summary>FR-19: moi lan cham mot dong, khong ten/lien he/noi dung CV; FR-23: chua dong y thi khong cham.</summary>
public sealed class ScoringLogTests
{
    private const string CvText = "Nguyen Van A, a@x.com, 0901234567. 3 nam kinh nghiem C#, Docker";

    private readonly InMemoryScoringLog _log = new();
    private readonly FakeRecruitmentReader _recruitment = new();
    private readonly InMemoryScoreRepository _scores = new();
    private readonly InMemoryJobRepository _jobs = new();
    private readonly InMemoryCacheRepository _cache = new();
    private readonly Guid _candidate = Guid.NewGuid();

    private CachedScoringService Cached(IAiScoringService scoring)
        => new(scoring, _cache, new AiScreeningOptions(), NullLogger<CachedScoringService>.Instance);

    private PreviewScoreHandler Preview(IAiScoringService scoring)
        => new(_recruitment, new SimpleAnonymizer(), Cached(scoring), new CountingQuota(), _log, TimeProvider.System);

    private ProcessScreeningHandler Process(IAiScoringService scoring)
        => new(_recruitment, new SimpleAnonymizer(), Cached(scoring), _scores, _jobs, _log, TimeProvider.System,
            NullLogger<ProcessScreeningHandler>.Instance);

    [Fact]
    public async Task Xem_truoc_ghi_ca_lan_trung_cache_va_khong_co_PII()
    {
        var cv = _recruitment.AddCv(_candidate, CvText);
        var job = _recruitment.AddJob(Guid.NewGuid());
        var handler = Preview(StubScoring.Returning(AdapterNames.OpenAi, 70));

        await handler.HandleAsync(_candidate, new ScorePreviewRequest(cv.CvId, job.JobId));
        await handler.HandleAsync(_candidate, new ScorePreviewRequest(cv.CvId, job.JobId));

        Assert.Equal([false, true], _log.Rows.Select(r => r.CacheHit));
        var row = _log.Rows[0];
        Assert.Equal((ScoringKind.Preview, _candidate, job.JobId, cv.CvId), (row.Kind, row.UserId!.Value, row.JobId, row.CvId!.Value));
        Assert.Equal((70, AdapterNames.OpenAi), (row.Score, row.AdapterUsed));
        Assert.Equal(64, row.CvHash.Length);
        Assert.NotEmpty(row.ModelVersion);
        Assert.NotEmpty(row.PromptVersion);
        var json = JsonSerializer.Serialize(_log.Rows);
        foreach (var secret in new[] { "Nguyen", "a@x.com", "0901234567", "Docker", "tu OpenAI" })
        {
            Assert.DoesNotContain(secret, json, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task Cham_don_va_cham_lo_ghi_diem_truoc_do()
    {
        var job = _recruitment.AddJob(Guid.NewGuid());
        var applicationId = _recruitment.AddApplication(job, _recruitment.AddCv(_candidate, CvText));
        var batch = ScreeningJob.Start(job.JobId, job.HrOwnerUserId, 1, DateTimeOffset.UtcNow);
        _jobs.Rows[batch.Id] = batch;

        await Process(StubScoring.Returning(AdapterNames.Keyword, 55)).HandleAsync(new ScreeningTask(applicationId, Guid.Empty));
        await Process(StubScoring.Returning(AdapterNames.OpenAi, 80)).HandleAsync(new ScreeningTask(applicationId, batch.Id));

        Assert.Equal(2, _log.Rows.Count);
        var apply = _log.Rows[0];
        Assert.Equal((ScoringKind.Apply, _candidate, applicationId), (apply.Kind, apply.UserId!.Value, apply.ApplicationId!.Value));
        Assert.Null(apply.PreviousScore);
        var rescored = _log.Rows[1];
        Assert.Equal((ScoringKind.Batch, job.HrOwnerUserId, batch.Id), (rescored.Kind, rescored.UserId!.Value, rescored.ScreeningJobId!.Value));
        Assert.Equal((80, 55, AdapterNames.Keyword), (rescored.Score, rescored.PreviousScore!.Value, rescored.PreviousAdapterUsed));
    }

    [Fact]
    public async Task Khong_ghi_duoc_nhat_ky_thi_khong_co_diem()
    {
        _log.Fail = true;
        var cv = _recruitment.AddCv(_candidate, CvText);
        var job = _recruitment.AddJob(Guid.NewGuid());
        var applicationId = _recruitment.AddApplication(job, cv);

        await Assert.ThrowsAsync<InvalidOperationException>(() => Preview(StubScoring.Returning(AdapterNames.OpenAi))
            .HandleAsync(_candidate, new ScorePreviewRequest(cv.CvId, job.JobId)));
        await Process(StubScoring.Returning(AdapterNames.OpenAi)).HandleAsync(new ScreeningTask(applicationId, Guid.Empty));

        Assert.Null(_scores.Rows[applicationId].Score);
    }

    [Fact]
    public async Task CV_chua_dong_y_thi_khong_goi_AI()
    {
        var cv = _recruitment.AddCv(_candidate, CvText) with { AiAllowed = false };
        _recruitment.Cvs[cv.CvId] = cv;
        var job = _recruitment.AddJob(Guid.NewGuid());
        var applicationId = _recruitment.AddApplication(job, cv);
        var scoring = StubScoring.Returning(AdapterNames.OpenAi);

        var preview = await Preview(scoring).HandleAsync(_candidate, new ScorePreviewRequest(cv.CvId, job.JobId));
        await Process(scoring).HandleAsync(new ScreeningTask(applicationId, Guid.Empty));

        Assert.True(preview.IsFailure);
        Assert.Equal(ScreeningStatus.Failed, _scores.Rows[applicationId].ScreeningStatus);
        Assert.Equal(0, scoring.Calls);
        Assert.Empty(_log.Rows);
    }

    [Fact]
    public async Task Xoa_du_lieu_ung_vien_thi_go_dinh_danh_khong_xoa_dong()
    {
        await using var db = Db.Create();
        var other = Guid.NewGuid();
        var erasedCv = Guid.NewGuid();
        ScoringLogEntry Row(Guid user, Guid cvId) => ScoringLogEntry.Record(
            ScoringKind.Batch, user, Guid.NewGuid(), cvId, "x", false,
            new ScreeningResult(new Score(1), "s", [], [], AdapterNames.Fake), "m", "p", DateTimeOffset.UtcNow,
            applicationId: Guid.NewGuid());
        var own = Row(_candidate, Guid.NewGuid());
        var batchByHr = Row(Guid.NewGuid(), erasedCv); // HR cham lo tren CV cua ung vien nay
        var unrelated = Row(other, Guid.NewGuid());
        db.AddRange(own, batchByHr, unrelated);
        await db.SaveChangesAsync();

        await new ScoringLogAnonymizer(db, TimeProvider.System).AnonymizeAsync(_candidate, [erasedCv]);
        await db.SaveChangesAsync();

        var rows = await db.Set<ScoringLogEntry>().ToListAsync();
        Assert.Equal(3, rows.Count);
        Assert.All([own, batchByHr], r => Assert.True(r is { UserId: null, CvId: null, ApplicationId: null, AnonymizedAt: not null }));
        Assert.True(unrelated is { UserId: not null, CvId: not null, AnonymizedAt: null });
    }

    [Fact]
    public async Task Het_han_luu_tru_chi_cat_dong_thuoc_ho_so_do_va_CV_bi_xoa()
    {
        await using var db = Db.Create();
        var (job, otherJob, hr) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var expired = new ExpiredApplicationRef(Guid.NewGuid(), job, Guid.NewGuid(), _candidate);
        var erasedCv = Guid.NewGuid();
        ScoringLogEntry Row(Guid user, Guid jobId, Guid cvId, Guid? applicationId = null) => ScoringLogEntry.Record(
            ScoringKind.Preview, user, jobId, cvId, "x", false,
            new ScreeningResult(new Score(1), "s", [], [], AdapterNames.Fake), "m", "p", DateTimeOffset.UtcNow,
            applicationId: applicationId);

        ScoringLogEntry[] cut =
        [
            Row(hr, job, expired.CvId, expired.ApplicationId), // cham lo tren don
            Row(_candidate, job, Guid.NewGuid()),              // xem truoc cung tin bang CV khac
            Row(_candidate, otherJob, erasedCv),               // CV bi xoa noi dung
        ];
        ScoringLogEntry[] kept =
        [
            Row(_candidate, otherJob, expired.CvId),           // tin khac, CV mac dinh con giu
            Row(Guid.NewGuid(), job, Guid.NewGuid()),          // nguoi khac cung tin
        ];
        db.AddRange(cut);
        db.AddRange(kept);
        await db.SaveChangesAsync();

        await new ScoringLogAnonymizer(db, TimeProvider.System).AnonymizeExpiredAsync([expired], [erasedCv]);

        Assert.All(cut, r => Assert.True(r is { UserId: null, CvId: null, ApplicationId: null, AnonymizedAt: not null }));
        Assert.All(kept, r => Assert.True(r is { UserId: not null, CvId: not null, AnonymizedAt: null }));
    }
}
