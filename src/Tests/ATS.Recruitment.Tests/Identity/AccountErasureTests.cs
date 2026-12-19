using ATS.Identity.Application.Contracts;
using ATS.Identity.Domain;
using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Tests.Support;
using ATS.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Xunit;
using JobApplication = ATS.Recruitment.Domain.Application;

namespace ATS.Recruitment.Tests.Identity;

/// <summary>
/// UC-12 / NC-12: ung vien tu xoa tai khoan va du lieu ca nhan (Nghi dinh 356/2025).
/// Chay tren wiring that (Identity + Recruitment, mot DbContext dung chung).
/// </summary>
public sealed class AccountErasureTests : IDisposable
{
    private readonly TestApp _app = new();

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task Sai_mat_khau_thi_khong_xoa_gi()
    {
        var (_, candidate, _, _, _) = await SetupAsync();

        var result = await Erase(candidate.UserId, "sai-mat-khau");

        Assert.Equal("validation", result.Error.Code);
        var user = await _app.Db().Set<User>().SingleAsync(u => u.Id == candidate.UserId);
        Assert.Equal("c@example.com", user.Email);
        Assert.True(user.IsActive);
        Assert.Equal(2, _app.Files.Files.Count);
    }

    [Fact]
    public async Task Xoa_thanh_cong_thi_tai_khoan_khong_con_dinh_danh_duoc()
    {
        var (_, candidate, _, _, _) = await SetupAsync();

        var result = await Erase(candidate.UserId);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Message : null);
        Assert.Equal(2, result.Value.CvCount);
        Assert.Equal(1, result.Value.ApplicationCount);

        var user = await _app.Db().Set<User>().SingleAsync(u => u.Id == candidate.UserId);
        Assert.True(user.IsErased);
        Assert.False(user.IsActive);
        Assert.Equal(User.ErasedFullName, user.FullName);
        Assert.DoesNotContain("c@example.com", user.Email, StringComparison.Ordinal);

        var profile = await _app.Db().Set<Candidate>().SingleAsync(c => c.UserId == candidate.UserId);
        Assert.Equal(Candidate.ErasedFullName, profile.FullName);
        Assert.Null(profile.Phone);
        Assert.Null(profile.Address);
    }

    [Fact]
    public async Task CV_da_nop_giu_dong_xoa_noi_dung_CV_chua_nop_xoa_han_file_xoa_het()
    {
        var (_, candidate, appliedCv, unusedCv, _) = await SetupAsync();

        await Erase(candidate.UserId);

        var cvs = await _app.Db().Set<Cv>().ToListAsync();
        var kept = Assert.Single(cvs);
        Assert.Equal(appliedCv.Id, kept.Id);
        Assert.True(kept.IsErased);
        Assert.Equal(Cv.ErasedName, kept.Name);
        Assert.Equal(string.Empty, kept.ExtractedText);
        Assert.DoesNotContain(cvs, c => c.Id == unusedCv.Id);
        Assert.Empty(_app.Files.Files);
    }

    [Fact]
    public async Task Don_giu_trang_thai_lam_lich_su_nhung_xoa_ghi_chu_HR()
    {
        var (_, candidate, _, _, application) = await SetupAsync();

        await Erase(candidate.UserId);

        var saved = await _app.Db().Set<JobApplication>().SingleAsync(a => a.Id == application.Id);
        Assert.Equal(ApplicationStatus.Screening, saved.Status);
        Assert.Null(saved.HrNote);
    }

    [Fact]
    public async Task HR_van_thay_don_nhung_khong_thay_ten_email_va_khong_tai_duoc_CV()
    {
        var (hr, candidate, _, _, application) = await SetupAsync();

        await Erase(candidate.UserId);

        var detail = await _app.Service<IApplicationService>().GetDetailAsync(hr, application.Id);
        Assert.True(detail.IsSuccess);
        Assert.Equal(Candidate.ErasedFullName, detail.Value.CandidateName);
        Assert.Null(detail.Value.CandidateEmail);
        Assert.Equal(Cv.ErasedName, detail.Value.CvName);

        var file = await _app.Service<IApplicationService>().GetCvFileAsync(hr, application.Id);
        Assert.Equal("not_found", file.Error.Code);
    }

    [Fact]
    public async Task Khong_dang_nhap_lai_duoc_nhung_dang_ky_moi_bang_email_cu_thi_duoc()
    {
        var (_, candidate, _, _, _) = await SetupAsync();

        await Erase(candidate.UserId);

        var login = await _app.Service<IAuthService>().LoginAsync(new LoginRequest("c@example.com", TestApp.Password));
        Assert.True(login.IsFailure);

        var again = await _app.RegisterAsync("c@example.com", "Candidate", "Dang Ky Lai");
        Assert.NotEqual(candidate.UserId, again.UserId);
    }

    [Fact]
    public async Task Xoa_lan_hai_tra_not_found()
    {
        var (_, candidate, _, _, _) = await SetupAsync();
        await Erase(candidate.UserId);

        var second = await Erase(candidate.UserId);

        Assert.Equal("not_found", second.Error.Code);
    }

    [Fact]
    public async Task Tai_khoan_HR_khong_tu_xoa_duoc()
    {
        var hr = await _app.RegisterAsync("hr2@example.com", "HR", "HR Khac");

        var result = await Erase(hr.UserId);

        Assert.Equal("forbidden", result.Error.Code);
    }

    [Fact]
    public async Task Quan_tri_vien_khong_mo_khoa_lai_tai_khoan_da_xoa()
    {
        var (_, candidate, _, _, _) = await SetupAsync();
        await Erase(candidate.UserId);

        var reopen = await _app.Service<IUserAdminService>()
            .UpdateUserAsync(Guid.NewGuid(), candidate.UserId, new UpdateUserRequest(IsActive: true, Role: null));

        Assert.Equal("validation", reopen.Error.Code);
    }

    [Fact]
    public void Xoa_doi_stamp_va_email_khong_trung_giua_cac_tai_khoan()
    {
        var a = User.Create("a@example.com", "hash", Role.Candidate, "A", DateTimeOffset.UtcNow);
        var b = User.Create("b@example.com", "hash", Role.Candidate, "B", DateTimeOffset.UtcNow);
        var stamp = a.SecurityStamp;

        a.Erase("random-hash");
        b.Erase("random-hash");

        Assert.NotEqual(stamp, a.SecurityStamp);
        Assert.NotEqual(a.Email, b.Email);
        Assert.True(a.IsErased);
        Assert.EndsWith("@" + User.ErasedEmailDomain, a.Email, StringComparison.Ordinal);
    }

    private Task<Result<DeleteAccountResponse>> Erase(Guid userId, string password = TestApp.Password)
        => _app.Service<IAccountErasureService>().DeleteMyAccountAsync(userId, new DeleteAccountRequest(password));

    /// <summary>HR + ung vien co 2 CV: mot CV da nop (don co ghi chu HR), mot CV chua nop.</summary>
    private async Task<(Guid Hr, AuthResponse Candidate, CvDto AppliedCv, CvDto UnusedCv, ApplicationDto Application)> SetupAsync()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR", "HR Chu Tin");
        var candidate = await _app.RegisterAsync("c@example.com", "Candidate", "Nguyen Thi Ung Vien");
        var job = await _app.CreateJobAsync(hr.UserId);
        var applied = await _app.UploadCvAsync(candidate.UserId, "CV da nop");
        var unused = await _app.UploadCvAsync(candidate.UserId, "CV chua nop");
        var application = await _app.ApplyAsync(candidate.UserId, job.Id, applied.Id);
        var noted = await _app.Service<IApplicationService>()
            .ChangeStatusAsync(hr.UserId, application.Id, new ChangeStatusRequest("Screening", "Ban Nguyen Thi Ung Vien goi lai sau"));
        Assert.True(noted.IsSuccess, noted.IsFailure ? noted.Error.Message : null);
        return (hr.UserId, candidate, applied, unused, application);
    }
}
