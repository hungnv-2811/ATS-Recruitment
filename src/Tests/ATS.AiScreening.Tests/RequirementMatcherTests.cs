using ATS.AiScreening.Application;
using ATS.AiScreening.Application.Contracts;
using ATS.AiScreening.Application.Handlers;
using ATS.AiScreening.Application.Scoring;
using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Services;
using ATS.AiScreening.Infrastructure.Scoring;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ATS.AiScreening.Tests;

/// <summary>Doi chieu tung yeu cau: trich dan phai co that trong CV, va mat theo CV.</summary>
public sealed class RequirementMatcherTests
{
    private const string CvText = "Kỹ năng: C#, Docker, Git\n- Xây dựng API bằng C# cho hệ thống bán hàng.\n5 năm kinh nghiệm lập trình.";

    private static RequirementCheck Of(IReadOnlyList<RequirementCheck> checks, string name)
        => Assert.Single(checks, c => c.Requirement == name);

    [Fact]
    public async Task So_tu_khoa_cho_ba_muc_va_trich_dung_cau()
    {
        var cv = await Cv.AnonAsync(CvText);
        var checks = RequirementMatcher.Match(cv, Cv.Jd(required: ["C#", "Kubernetes", "Giao tiếp tốt"], nice: ["Docker"], minYears: 3));

        Assert.Equal(["C#", "Kubernetes", "Giao tiếp tốt", "Docker", "Từ 3 năm kinh nghiệm"], checks.Select(c => c.Requirement));
        Assert.Equal("Xây dựng API bằng C# cho hệ thống bán hàng", Of(checks, "C#").Quote(cv.Text)); // khong lay dong liet ke
        Assert.Equal(RequirementStatus.NotFound, Of(checks, "Kubernetes").Status);
        Assert.Equal(RequirementStatus.Unclear, Of(checks, "Giao tiếp tốt").Status); // yeu cau tu do: khong ket luan la thieu
        Assert.False(Of(checks, "Docker").IsRequired);
        Assert.Equal(RequirementStatus.Met, Of(checks, "Từ 3 năm kinh nghiệm").Status);
        Assert.Contains("5 năm", Of(checks, "Từ 3 năm kinh nghiệm").Quote(cv.Text), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Trich_dan_mo_hinh_bia_ra_thi_bi_loai()
    {
        var cv = await Cv.AnonAsync(CvText);
        var checks = RequirementMatcher.FromClaims(
            [
                new("Kubernetes", "met", "Vận hành cụm Kubernetes 50 node"),
                new("Docker", "met", "Dùng Docker trong mọi dự án"),
                new("C#", "met", "xây dựng  API bằng C#"),
                new("Git", "not_found", ""),
                new("Yêu cầu tự thêm", "met", "C#"),
            ],
            cv,
            Cv.Jd(required: ["Kubernetes", "Docker", "C#", "Git"]));

        Assert.Equal(4, checks.Count);
        Assert.Equal(RequirementStatus.Unclear, Of(checks, "Kubernetes").Status);
        Assert.Null(Of(checks, "Kubernetes").Quote(cv.Text));
        Assert.Equal("Kỹ năng: C#, Docker, Git", Of(checks, "Docker").Quote(cv.Text)); // thay bang doan that
        Assert.Equal("Xây dựng API bằng C#", Of(checks, "C#").Quote(cv.Text));
        Assert.Equal(RequirementStatus.NotFound, Of(checks, "Git").Status);
    }

    [Fact]
    public async Task Cau_dai_thi_trich_dan_bi_cat_nhung_van_chua_ky_nang()
    {
        var filler = string.Join(' ', Enumerable.Repeat("mô tả công việc", 60));
        var cv = await Cv.AnonAsync($"{filler} Docker {filler}");

        var quote = Of(RequirementMatcher.Match(cv, Cv.Jd(required: ["Docker"])), "Docker").Quote(cv.Text);

        Assert.NotNull(quote);
        Assert.InRange(quote.Length, 20, RequirementMatcher.MaxQuoteLength);
        Assert.Contains("Docker", quote, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Trich_dan_khong_lo_thong_tin_ca_nhan()
    {
        var cv = await Cv.AnonAsync("Liên hệ an.nguyen@gmail.com 0912345678 để hỏi về dự án C#");

        var quote = Of(RequirementMatcher.Match(cv, Cv.Jd(required: ["C#"])), "C#").Quote(cv.Text);

        Assert.DoesNotContain("an.nguyen", quote, StringComparison.Ordinal);
        Assert.DoesNotContain("0912345678", quote, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Xem_truoc_goi_y_CV_khac_cua_chinh_minh_va_khong_ton_them_luot()
    {
        var candidate = Guid.NewGuid();
        var recruitment = new FakeRecruitmentReader();
        var current = recruitment.AddCv(candidate, "Lập trình viên C#.");
        var other = recruitment.AddCv(candidate, "Triển khai bằng Docker và PostgreSQL.");
        recruitment.AddCv(Guid.NewGuid(), "Người khác: Docker, PostgreSQL.");
        var job = recruitment.AddJob(Guid.NewGuid());
        var quota = new CountingQuota();
        var scoring = StubScoring.Returning(AdapterNames.OpenAi);
        var handler = new PreviewScoreHandler(
            recruitment,
            new SimpleAnonymizer(),
            new CachedScoringService(scoring, new InMemoryCacheRepository(), new AiScreeningOptions(), NullLogger<CachedScoringService>.Instance),
            quota,
            new InMemoryScoreRepository(),
            new InMemoryScoringLog(),
            TimeProvider.System);

        var first = (await handler.HandleAsync(candidate, new ScorePreviewRequest(current.CvId, job.JobId))).Value;
        var cached = (await handler.HandleAsync(candidate, new ScorePreviewRequest(current.CvId, job.JobId))).Value;

        var match = Assert.Single(first.OtherCvMatches);
        Assert.Equal(other.CvId, match.CvId);
        Assert.Equal(["PostgreSQL", "Docker"], match.Skills);
        Assert.Equal(first.Requirements, cached.Requirements);
        Assert.Equal(1, scoring.Calls);
        Assert.Equal(1, quota.PreviewUsed);
    }

    [Fact]
    public async Task CV_bi_xoa_hoac_tin_bi_sua_thi_diem_con_nhung_trich_dan_mat()
    {
        var hr = Guid.NewGuid();
        var recruitment = new FakeRecruitmentReader();
        var cv = recruitment.AddCv(Guid.NewGuid(), CvText);
        var job = recruitment.AddJob(hr, "C#, Docker");
        var application = recruitment.AddApplication(job, cv);
        var anonymizer = new SimpleAnonymizer();
        var anonymized = await anonymizer.AnonymizeAsync(CvText);
        var jd = JobRequirementParser.Parse(job);
        var scores = new InMemoryScoreRepository();
        var score = Domain.Entities.AiScore.CreatePending(application, DateTimeOffset.UtcNow);
        score.TryApply(
            new ScreeningResult(new Score(80), "ok", [], [], AdapterNames.Keyword) { Requirements = RequirementMatcher.Match(anonymized, jd) },
            "m", null, CachedScoringService.InputHash(anonymized, jd), DateTimeOffset.UtcNow);
        await scores.UpsertAsync(score);
        var queries = new AiScreeningQueries(recruitment, scores, null!, new CountingQuota(), new InMemoryScoringLog(), anonymizer, TimeProvider.System);

        var before = (await queries.GetAiScoreAsync(hr, "HR", application)).Value;
        recruitment.Jobs[job.JobId] = job with { Requirements = "C#, Docker, Git" };
        var edited = (await queries.GetAiScoreAsync(hr, "HR", application)).Value;
        recruitment.Jobs[job.JobId] = job;
        recruitment.Cvs[cv.CvId] = cv with { ExtractedText = string.Empty };
        var erased = (await queries.GetAiScoreAsync(hr, "HR", application)).Value;

        Assert.All(before.Requirements, r => Assert.NotNull(r.Evidence));
        Assert.All(edited.Requirements.Concat(erased.Requirements), r => Assert.Null(r.Evidence));
        Assert.Equal(80, erased.Score);
        Assert.Equal(2, erased.Requirements.Count);
    }
}
