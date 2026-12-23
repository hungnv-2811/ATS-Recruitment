using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Application.Ports;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Tests.Support;
using ATS.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using JobApplication = ATS.Recruitment.Domain.Application;

namespace ATS.Recruitment.Tests.Services;

public sealed class ApplicationServiceTests : IDisposable
{
    private readonly TestApp _app = new();

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task Nop_don_thanh_cong_tao_don_Applied_va_nho_AI_cham()
    {
        var (hr, candidate, job, cv) = await SetupAsync();

        var dto = await _app.ApplyAsync(candidate, job.Id, cv.Id);

        Assert.Equal("Applied", dto.Status);
        Assert.Equal("Pending", dto.ScreeningStatus);
        Assert.Equal(job.Title, dto.JobTitle);
        Assert.Equal(cv.Name, dto.CvName);
        Assert.Null(dto.AiScore);
        Assert.Equal(dto.Id, Assert.Single(_app.Trigger.Requested));
        Assert.NotEqual(Guid.Empty, hr);
    }

    [Fact]
    public async Task Nop_trung_tin_tra_Conflict()
    {
        var (_, candidate, job, cv) = await SetupAsync();
        await _app.ApplyAsync(candidate, job.Id, cv.Id);

        var again = await _app.Service<IApplicationService>().ApplyAsync(candidate, new ApplyRequest(job.Id, cv.Id));

        Assert.Equal("conflict", again.Error.Code);
        Assert.Single(_app.Db().Set<JobApplication>());
    }

    [Fact]
    public async Task Nop_bang_CV_cua_nguoi_khac_bi_tu_choi()
    {
        var (_, _, job, cvOfSomeoneElse) = await SetupAsync();
        var intruder = await _app.RegisterAsync("intruder@example.com");

        var result = await _app.Service<IApplicationService>()
            .ApplyAsync(intruder.UserId, new ApplyRequest(job.Id, cvOfSomeoneElse.Id));

        Assert.Equal("not_found", result.Error.Code);
        Assert.Empty(_app.Db().Set<JobApplication>());
    }

    [Fact]
    public async Task Nop_vao_tin_da_dong_tra_Validation()
    {
        var (hr, candidate, job, cv) = await SetupAsync();
        Assert.True((await _app.Service<IJobService>().CloseAsync(hr, job.Id)).IsSuccess);

        var result = await _app.Service<IApplicationService>().ApplyAsync(candidate, new ApplyRequest(job.Id, cv.Id));

        Assert.Equal("validation", result.Error.Code);
    }

    [Fact]
    public async Task Nop_vao_tin_Draft_tra_Validation()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var candidate = await _app.RegisterAsync("c@example.com");
        var draft = await _app.CreateJobAsync(hr.UserId, publish: false);
        var cv = await _app.UploadCvAsync(candidate.UserId);

        var result = await _app.Service<IApplicationService>().ApplyAsync(candidate.UserId, new ApplyRequest(draft.Id, cv.Id));

        Assert.Equal("validation", result.Error.Code);
    }

    [Fact]
    public async Task Trigger_AI_loi_van_nop_don_thanh_cong_RB9()
    {
        var (_, candidate, job, cv) = await SetupAsync();
        _app.Trigger.Fail = true;

        var result = await _app.Service<IApplicationService>().ApplyAsync(candidate, new ApplyRequest(job.Id, cv.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal(result.Value.Id, (await _app.Db().Set<JobApplication>().SingleAsync()).Id);
    }

    [Fact]
    public async Task Danh_sach_HR_xep_diem_giam_dan_chua_cham_o_cuoi()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var job = await _app.CreateJobAsync(hr.UserId);
        var ids = new List<Guid>();
        foreach (var name in new[] { "Chua Cham", "Diem Thap", "Diem Cao" })
        {
            var c = await _app.RegisterAsync($"{name.Replace(' ', '.')}@example.com", fullName: name);
            var cv = await _app.UploadCvAsync(c.UserId);
            ids.Add((await _app.ApplyAsync(c.UserId, job.Id, cv.Id)).Id);
            _app.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        _app.Scores.Scores[ids[1]] = new ApplicationAiScore(40, "Thieu kinh nghiem", "Keyword", "Scored");
        _app.Scores.Scores[ids[2]] = new ApplicationAiScore(85, "Phu hop", "OpenAI", "Scored");

        var ranked = (await _app.Service<IApplicationService>().ListForJobAsync(hr.UserId, job.Id, null)).Value.Items;

        Assert.Equal(new[] { "Diem Cao", "Diem Thap", "Chua Cham" }, ranked.Select(r => r.CandidateName));
        Assert.Equal("OpenAI", ranked[0].AiAdapterUsed);
        Assert.Equal("Pending", ranked[2].ScreeningStatus);
        Assert.Null(ranked[2].AiScore);
    }

    [Fact]
    public async Task Xep_hang_gom_theo_bac_tang_cham_truoc_roi_moi_toi_diem_va_co_phan_trang()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var job = await _app.CreateJobAsync(hr.UserId);
        foreach (var (name, score, adapter) in new[] { ("Tu Khoa 90", 90, "Keyword"), ("AI 50", 50, "OpenAI"), ("Ngu Nghia 70", 70, "Embedding"), ("AI 60", 60, "OpenAI") })
        {
            var c = await _app.RegisterAsync($"{name.Replace(' ', '.')}@example.com", fullName: name);
            var app = await _app.ApplyAsync(c.UserId, job.Id, (await _app.UploadCvAsync(c.UserId)).Id);
            _app.Scores.Scores[app.Id] = new ApplicationAiScore(score, null, adapter, "Scored");
        }

        var service = _app.Service<IApplicationService>();
        var first = (await service.ListForJobAsync(hr.UserId, job.Id, null, page: 1, pageSize: 3)).Value;
        var second = (await service.ListForJobAsync(hr.UserId, job.Id, null, page: 2, pageSize: 3)).Value;

        Assert.Equal(4, first.Total);
        Assert.Equal(["AI 60", "AI 50", "Ngu Nghia 70"], first.Items.Select(r => r.CandidateName));
        Assert.Equal(["Tu Khoa 90"], second.Items.Select(r => r.CandidateName));
    }

    [Fact]
    public async Task HR_khong_so_huu_tin_khong_xem_duoc_danh_sach()
    {
        var (_, _, job, _) = await SetupAsync();
        var otherHr = await _app.RegisterAsync("hr2@example.com", "HR");

        var result = await _app.Service<IApplicationService>().ListForJobAsync(otherHr.UserId, job.Id, null);

        Assert.Equal("forbidden", result.Error.Code);
    }

    [Fact]
    public async Task Chuyen_trang_thai_dung_luat_va_sai_luat()
    {
        var (hr, candidate, job, cv) = await SetupAsync();
        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id);
        var service = _app.Service<IApplicationService>();

        var skip = await service.ChangeStatusAsync(hr, app.Id, new ChangeStatusRequest("Hired", null));
        var ok = await _app.Service<IApplicationService>().ChangeStatusAsync(hr, app.Id, new ChangeStatusRequest("screening", "CV tot"));

        Assert.Equal("validation", skip.Error.Code);
        Assert.True(ok.IsSuccess);
        var saved = await _app.Db().Set<JobApplication>().SingleAsync();
        Assert.Equal(ApplicationStatus.Screening, saved.Status);
        Assert.Equal("CV tot", saved.HrNote);
    }

    [Fact]
    public async Task Tu_choi_kem_ly_do_thi_gui_email_va_ung_vien_thay_ly_do()
    {
        var (hr, candidate, job, cv) = await SetupAsync();
        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id);
        var before = _app.Email.Sent.Count;

        var result = await _app.Service<IApplicationService>().ChangeStatusAsync(
            hr, app.Id, new ChangeStatusRequest("Rejected", "ghi chu noi bo", "PositionFilled", NotifyCandidate: true));

        Assert.True(result.IsSuccess);
        var mail = Assert.Single(_app.Email.Sent.Skip(before));
        Assert.Equal("c@example.com", mail.ToAddress);
        Assert.Contains("vị trí đã tuyển đủ người", mail.PlainTextBody, StringComparison.Ordinal);
        Assert.DoesNotContain("ghi chu noi bo", mail.HtmlBody + mail.PlainTextBody, StringComparison.Ordinal);
        Assert.Equal("PositionFilled", Assert.Single((await _app.Service<IApplicationService>().ListMineAsync(candidate)).Value).RejectionReason);
        Assert.NotNull((await _app.Service<IApplicationService>().GetDetailAsync(hr, app.Id)).Value.ResultEmailSentAt);
        Assert.Null((await _app.Service<IApplicationService>().GetDetailAsync(candidate, app.Id)).Value.ResultEmailSentAt);

        var again = await _app.Service<IApplicationService>().SendResultEmailAsync(hr, app.Id);
        Assert.Equal("conflict", again.Error.Code);
    }

    [Fact]
    public async Task Email_ket_qua_loi_thi_trang_thai_van_luu_va_gui_lai_duoc()
    {
        var (hr, candidate, job, cv) = await SetupAsync();
        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id);
        _app.Email.Fail = true;

        var changed = await _app.Service<IApplicationService>().ChangeStatusAsync(
            hr, app.Id, new ChangeStatusRequest("Rejected", null, "Other", NotifyCandidate: true));
        var failed = await _app.Service<IApplicationService>().SendResultEmailAsync(hr, app.Id);
        _app.Email.Fail = false;
        var resent = await _app.Service<IApplicationService>().SendResultEmailAsync(hr, app.Id);

        Assert.True(changed.IsSuccess);
        Assert.Equal("external_service", failed.Error.Code);
        Assert.True(resent.IsSuccess);
        Assert.DoesNotContain("Lý do", _app.Email.Sent[^1].PlainTextBody, StringComparison.Ordinal);
        Assert.Equal(ApplicationStatus.Rejected, (await _app.Db().Set<JobApplication>().SingleAsync()).Status);
    }

    [Fact]
    public async Task Khong_yeu_cau_thi_khong_gui_email_va_nguoi_khac_khong_gui_duoc()
    {
        var (hr, candidate, job, cv) = await SetupAsync();
        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id);
        var before = _app.Email.Sent.Count;

        var early = await _app.Service<IApplicationService>().SendResultEmailAsync(hr, app.Id);
        await _app.Service<IApplicationService>().ChangeStatusAsync(hr, app.Id, new ChangeStatusRequest("Rejected", null));
        var otherHr = await _app.RegisterAsync("hr-khac@example.com", "HR");
        var stranger = await _app.Service<IApplicationService>().SendResultEmailAsync(otherHr.UserId, app.Id);

        Assert.Equal("validation", early.Error.Code);
        Assert.Equal("forbidden", stranger.Error.Code);
        Assert.Equal(before, _app.Email.Sent.Count);
    }

    [Theory]
    [InlineData("Rejected", "KhongCo")]
    [InlineData("Rejected", "0")]
    [InlineData("Screening", "Other")]
    public async Task Ly_do_tu_choi_sai_thi_bao_loi_va_khong_doi_trang_thai(string status, string reason)
    {
        var (hr, candidate, job, cv) = await SetupAsync();
        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id);

        var result = await _app.Service<IApplicationService>().ChangeStatusAsync(hr, app.Id, new ChangeStatusRequest(status, null, reason));

        Assert.Equal("validation", result.Error.Code);
        Assert.Equal(ApplicationStatus.Applied, (await _app.Db().Set<JobApplication>().SingleAsync()).Status);
    }

    [Fact]
    public async Task HR_mo_ho_so_thi_ung_vien_thay_da_xem_va_chi_ghi_lan_dau()
    {
        var (hr, candidate, job, cv) = await SetupAsync();
        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id);

        await _app.Service<IApplicationService>().GetDetailAsync(candidate, app.Id);
        Assert.Null(Assert.Single((await _app.Service<IApplicationService>().ListMineAsync(candidate)).Value).ViewedAt);

        var first = _app.Clock.GetUtcNow();
        await _app.Service<IApplicationService>().GetDetailAsync(hr, app.Id);
        _app.Clock.Advance(TimeSpan.FromDays(1));
        await _app.Service<IApplicationService>().GetDetailAsync(hr, app.Id);

        Assert.Equal(first, Assert.Single((await _app.Service<IApplicationService>().ListMineAsync(candidate)).Value).ViewedAt);
    }

    [Fact]
    public async Task Ung_vien_xem_chi_tiet_don_cua_minh_khong_thay_ghi_chu_HR()
    {
        var (hr, candidate, job, cv) = await SetupAsync();
        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id);
        await _app.Service<IApplicationService>().ChangeStatusAsync(hr, app.Id, new ChangeStatusRequest("Screening", "Ghi chu noi bo"));

        var asCandidate = await _app.Service<IApplicationService>().GetDetailAsync(candidate, app.Id);
        var asHr = await _app.Service<IApplicationService>().GetDetailAsync(hr, app.Id);
        var stranger = await _app.RegisterAsync("stranger@example.com");
        var asStranger = await _app.Service<IApplicationService>().GetDetailAsync(stranger.UserId, app.Id);

        Assert.Null(asCandidate.Value.HrNote);
        Assert.Equal("Ghi chu noi bo", asHr.Value.HrNote);
        Assert.Equal("c@example.com", asHr.Value.CandidateEmail);
        Assert.Equal("forbidden", asStranger.Error.Code);
    }

    [Fact]
    public async Task HR_thay_hoat_dong_gan_nhat_cua_ung_vien_ung_vien_thi_khong()
    {
        var (hr, candidate, job, cv) = await SetupAsync();
        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id);
        _app.Clock.Advance(TimeSpan.FromDays(3));
        await _app.UploadCvAsync(candidate, "CV moi");
        var lastAction = _app.Clock.GetUtcNow();
        _app.Clock.Advance(TimeSpan.FromDays(2));

        var asHr = await _app.Service<IApplicationService>().GetDetailAsync(hr, app.Id);
        var asCandidate = await _app.Service<IApplicationService>().GetDetailAsync(candidate, app.Id);

        Assert.Equal(lastAction, asHr.Value.CandidateLastActiveAt);
        Assert.True(asHr.Value.CandidateRecentlyActive);
        Assert.Null(asCandidate.Value.CandidateLastActiveAt);
        Assert.Null(asCandidate.Value.CandidateRecentlyActive);
    }

    [Fact]
    public async Task Qua_30_ngay_khong_hoat_dong_thi_khong_con_tinh_la_dang_tim_viec()
    {
        var (hr, candidate, job, cv) = await SetupAsync();
        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id);
        _app.Clock.Advance(TimeSpan.FromDays(31));

        var asHr = await _app.Service<IApplicationService>().GetDetailAsync(hr, app.Id);

        Assert.False(asHr.Value.CandidateRecentlyActive);
    }

    [Fact]
    public async Task HR_doi_trang_thai_khong_tinh_la_ung_vien_hoat_dong()
    {
        var (hr, candidate, job, cv) = await SetupAsync();
        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id);
        var applied = (await _app.Service<IApplicationService>().GetDetailAsync(hr, app.Id)).Value.CandidateLastActiveAt;
        _app.Clock.Advance(TimeSpan.FromDays(5));
        await _app.Service<IApplicationService>().ChangeStatusAsync(hr, app.Id, new ChangeStatusRequest("Screening", null));

        var asHr = await _app.Service<IApplicationService>().GetDetailAsync(hr, app.Id);

        Assert.Equal(applied, asHr.Value.CandidateLastActiveAt);
    }

    [Fact]
    public async Task Lich_su_ung_tuyen_cua_ung_vien_kem_diem_AI()
    {
        var (_, candidate, job, cv) = await SetupAsync();
        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id);
        _app.Scores.Scores[app.Id] = new ApplicationAiScore(70, "Kha", "Fake", "Scored");

        var mine = (await _app.Service<IApplicationService>().ListMineAsync(candidate)).Value;

        var only = Assert.Single(mine);
        Assert.Equal(70, only.AiScore);
        Assert.Equal("Scored", only.ScreeningStatus);
    }

    [Fact]
    public async Task IRecruitmentQueries_tra_snapshot_cho_AiScreening()
    {
        var (hr, candidate, job, cv) = await SetupAsync();
        var app = await _app.ApplyAsync(candidate, job.Id, cv.Id);

        var snapshot = await _app.Service<IRecruitmentQueries>().GetApplicationAsync(app.Id);

        Assert.NotNull(snapshot);
        Assert.Equal("Applied", snapshot.Status);
        Assert.Equal(hr, snapshot.Job.HrOwnerUserId);
        Assert.Equal("Open", snapshot.Job.Status);
        Assert.Equal(candidate, snapshot.Cv.CandidateUserId);
        Assert.False(string.IsNullOrEmpty(snapshot.Cv.ExtractedText));
        // Thong tin chu CV di kem de AiScreening go khoi CV.
        Assert.False(string.IsNullOrEmpty(snapshot.Cv.OwnerFullName));
        Assert.Contains("@", snapshot.Cv.OwnerEmail, StringComparison.Ordinal);
        Assert.Equal([app.Id], await _app.Service<IRecruitmentQueries>().ListApplicationIdsByJobAsync(job.Id));
    }

    [Fact]
    public async Task Nop_trung_dong_thoi_bi_database_chan_tra_Conflict_khong_500()
    {
        // Gia lap race: request thu hai da qua ExistsAsync, toi luc SaveChanges thi unique
        // (job_id, candidate_id) cua Postgres chan → AtsDbContext nem DuplicateKeyException.
        var unitOfWork = new DuplicateOnDemandUnitOfWork();
        using var app = new TestApp(s => s.AddScoped<IUnitOfWork>(sp =>
            unitOfWork.Wrap(sp.GetRequiredService<ATS.Persistence.AtsDbContext>())));
        var hr = await app.RegisterAsync("hr2@example.com", "HR", "HR");
        var candidate = await app.RegisterAsync("c2@example.com", "Candidate", "Ung Vien");
        var job = await app.CreateJobAsync(hr.UserId);
        var cv = await app.UploadCvAsync(candidate.UserId);

        unitOfWork.ThrowOnNextSave = true;
        var result = await app.Service<IApplicationService>().ApplyAsync(candidate.UserId, new ApplyRequest(job.Id, cv.Id));

        Assert.Equal("conflict", result.Error.Code);
        Assert.Empty(app.Trigger.Requested);
    }

    private sealed class DuplicateOnDemandUnitOfWork
    {
        public bool ThrowOnNextSave { get; set; }

        public IUnitOfWork Wrap(IUnitOfWork inner) => new Wrapper(this, inner);

        private sealed class Wrapper(DuplicateOnDemandUnitOfWork owner, IUnitOfWork inner) : IUnitOfWork
        {
            public Task<int> SaveChangesAsync(CancellationToken ct = default)
            {
                if (!owner.ThrowOnNextSave)
                {
                    return inner.SaveChangesAsync(ct);
                }

                owner.ThrowOnNextSave = false;
                throw new DuplicateKeyException("ix_applications_job_id_candidate_id", "trung", new InvalidOperationException());
            }
        }
    }

    private async Task<(Guid Hr, Guid Candidate, JobDto Job, CvDto Cv)> SetupAsync()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR", "HR Chu Tin");
        var candidate = await _app.RegisterAsync("c@example.com", "Candidate", "Ung Vien");
        var job = await _app.CreateJobAsync(hr.UserId);
        var cv = await _app.UploadCvAsync(candidate.UserId);
        return (hr.UserId, candidate.UserId, job, cv);
    }
}
