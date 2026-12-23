using ATS.AiScreening.Application;
using ATS.AiScreening.Application.Handlers;
using ATS.AiScreening.Application.Ports;
using ATS.AiScreening.Application.Scoring;
using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Entities;
using ATS.AiScreening.Domain.Ports;
using ATS.AiScreening.Domain.Services;
using ATS.AiScreening.Infrastructure.Scoring;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ATS.AiScreening.Tests;

/// <summary>QĐ-C2 (docs/phan-tich.md 3.9): thu bac tang va quy tac "diem chinh thuc".</summary>
public sealed class ScoreTierTests
{
    [Fact]
    public void Thu_bac_AI_tren_Ngu_nghia_tren_Tu_khoa()
    {
        Assert.True(ScoreTier.Rank(AdapterNames.OpenAi) > ScoreTier.Rank(AdapterNames.Embedding));
        Assert.True(ScoreTier.Rank(AdapterNames.Embedding) > ScoreTier.Rank(AdapterNames.Keyword));
        Assert.True(ScoreTier.Rank(AdapterNames.Keyword) > ScoreTier.Rank(null));
        Assert.Equal(ScoreTier.Ai, ScoreTier.Rank(AdapterNames.Fake));
    }

    [Theory]
    [InlineData(AdapterNames.OpenAi, false)]
    [InlineData(AdapterNames.Fake, false)]
    [InlineData(AdapterNames.Embedding, true)]
    [InlineData(AdapterNames.Keyword, true)]
    [InlineData(null, false)]
    public void Diem_duoi_tang_AI_la_tam_thoi(string? adapter, bool provisional)
        => Assert.Equal(provisional, ScoreTier.IsProvisional(adapter));
}

public sealed class OfficialScoreRetryTests
{
    private readonly FakeRecruitmentReader _recruitment = new();
    private readonly InMemoryScoreRepository _scores = new();
    private readonly InMemoryJobRepository _jobs = new();
    private readonly InMemoryCacheRepository _cache = new();
    private readonly InMemoryScoringLog _log = new();

    private ProcessScreeningHandler Handler(IAiScoringService scoring)
        => new(
            _recruitment,
            new SimpleAnonymizer(),
            new CachedScoringService(scoring, _cache, new AiScreeningOptions(), NullLogger<CachedScoringService>.Instance),
            _scores,
            _jobs,
            _log,
            TimeProvider.System,
            NullLogger<ProcessScreeningHandler>.Instance);

    [Fact]
    public async Task Cham_lai_loi_thi_giu_diem_cu_va_ghi_ly_do()
    {
        var job = _recruitment.AddJob(Guid.NewGuid());
        var applicationId = _recruitment.AddApplication(job, _recruitment.AddCv(Guid.NewGuid(), "C#, Docker"));

        // Lan 1: Tu khoa (khong ghi cache) → co diem tam thoi.
        await Handler(StubScoring.Returning(AdapterNames.Keyword, 61)).HandleAsync(new ScreeningTask(applicationId, Guid.Empty));
        Assert.True(_scores.Rows[applicationId].IsProvisional);

        // Lan 2: moi tang deu loi → KHONG duoc xoa diem dang co.
        await Handler(StubScoring.Throwing()).HandleAsync(new ScreeningTask(applicationId, Guid.Empty));

        var score = _scores.Rows[applicationId];
        Assert.Equal(ScreeningStatus.Scored, score.ScreeningStatus);
        Assert.Equal(61, score.Score);
        Assert.Equal(AdapterNames.Keyword, score.AdapterUsed);
        Assert.StartsWith("Lần chấm lại lỗi", score.FailureReason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Tang_AI_cham_duoc_sau_thi_thay_diem_tam_thoi()
    {
        var job = _recruitment.AddJob(Guid.NewGuid());
        var applicationId = _recruitment.AddApplication(job, _recruitment.AddCv(Guid.NewGuid(), "C#, PostgreSQL"));

        await Handler(StubScoring.Returning(AdapterNames.Keyword, 55)).HandleAsync(new ScreeningTask(applicationId, Guid.Empty));
        await Handler(StubScoring.Returning(AdapterNames.OpenAi, 80)).HandleAsync(new ScreeningTask(applicationId, Guid.Empty));

        var score = _scores.Rows[applicationId];
        Assert.Equal(80, score.Score);
        Assert.False(score.IsProvisional);
        Assert.Null(score.FailureReason);
    }

    [Fact]
    public async Task Chua_tung_co_diem_ma_loi_thi_van_Failed()
    {
        var job = _recruitment.AddJob(Guid.NewGuid());
        var applicationId = _recruitment.AddApplication(job, _recruitment.AddCv(Guid.NewGuid(), "C#"));

        await Handler(StubScoring.Throwing()).HandleAsync(new ScreeningTask(applicationId, Guid.Empty));

        Assert.Equal(ScreeningStatus.Failed, _scores.Rows[applicationId].ScreeningStatus);
        Assert.Null(_scores.Rows[applicationId].Score);
    }
}
