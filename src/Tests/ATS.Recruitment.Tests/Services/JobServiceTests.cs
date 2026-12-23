using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Tests.Support;
using Xunit;

namespace ATS.Recruitment.Tests.Services;

public sealed class JobServiceTests : IDisposable
{
    private readonly TestApp _app = new();

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task Danh_sach_cong_khai_chi_co_tin_Open_va_loc_theo_tu_khoa()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        await _app.CreateJobAsync(hr.UserId, publish: true, title: "Backend .NET");
        await _app.CreateJobAsync(hr.UserId, publish: true, title: "Frontend React");
        await _app.CreateJobAsync(hr.UserId, publish: false, title: "Backend Draft");

        var all = (await _app.Service<IJobService>().SearchAsync(new JobSearchQuery(null, null, null))).Value;
        var backend = (await _app.Service<IJobService>().SearchAsync(new JobSearchQuery("backend", "ha noi", "fulltime"))).Value;

        Assert.Equal(2, all.Total);
        Assert.All(all.Items, j => Assert.Equal("Open", j.Status));
        Assert.Equal("Backend .NET", Assert.Single(backend.Items).Title);
    }

    [Fact]
    public async Task Tin_Draft_chi_chu_tin_xem_duoc()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var draft = await _app.CreateJobAsync(hr.UserId, publish: false);

        var anonymous = await _app.Service<IJobService>().GetAsync(draft.Id, null);
        var owner = await _app.Service<IJobService>().GetAsync(draft.Id, hr.UserId);

        Assert.Equal("not_found", anonymous.Error.Code);
        Assert.Equal("Draft", owner.Value.Status);
        Assert.Null(owner.Value.PostedAt);
    }

    [Fact]
    public async Task HR_khac_khong_sua_dong_dang_duoc_tin()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var other = await _app.RegisterAsync("hr2@example.com", "HR");
        var job = await _app.CreateJobAsync(hr.UserId, publish: false);
        var service = _app.Service<IJobService>();

        Assert.Equal("forbidden", (await service.PublishAsync(other.UserId, job.Id)).Error.Code);
        Assert.Equal("forbidden", (await service.CloseAsync(other.UserId, job.Id)).Error.Code);
        Assert.Equal("forbidden", (await service.UpdateAsync(other.UserId, job.Id, new UpdateJobRequest("X", null, null, null, null))).Error.Code);
    }

    [Fact]
    public async Task Publish_roi_sua_tin_va_dem_so_don()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var job = await _app.CreateJobAsync(hr.UserId, publish: false);

        Assert.True((await _app.Service<IJobService>().PublishAsync(hr.UserId, job.Id)).IsSuccess);
        var updated = await _app.Service<IJobService>()
            .UpdateAsync(hr.UserId, job.Id, new UpdateJobRequest("Senior Backend", null, null, null, "Contract"));

        Assert.Equal("Senior Backend", updated.Value.Title);
        Assert.Equal("Contract", updated.Value.EmploymentType);
        Assert.Equal("Open", updated.Value.Status);
        Assert.Equal(_app.Clock.Now, updated.Value.PostedAt);
        Assert.Equal(0, updated.Value.ApplicationCount);
    }

    [Fact]
    public async Task Qua_han_thi_chan_nop_an_khoi_tim_kiem_nhung_van_xem_duoc_va_xoa_han_thi_nop_lai_duoc()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var candidate = await _app.RegisterAsync("c@example.com");
        var cv = await _app.UploadCvAsync(candidate.UserId);
        var today = new DateOnly(2026, 11, 16);
        var job = (await _app.Service<IJobService>().CreateAsync(
            hr.UserId, new CreateJobRequest("T", "D", null, null, "FullTime", true, "Bao hiem", today))).Value;
        Assert.Equal(today, job.Deadline);

        _app.Clock.Now = new DateTimeOffset(2026, 11, 16, 17, 0, 0, TimeSpan.Zero); // vua sang ngay 17 o VN

        var apply = await _app.Service<IApplicationService>().ApplyAsync(candidate.UserId, new ApplyRequest(job.Id, cv.Id));
        Assert.Equal("validation", apply.Error.Code);
        Assert.Empty((await _app.Service<IJobService>().SearchAsync(new JobSearchQuery(null, null, null))).Value.Items);
        var seen = (await _app.Service<IJobService>().GetAsync(job.Id, null)).Value;
        Assert.True(seen.IsExpired);
        Assert.Equal("Open", seen.Status);
        Assert.True((await _app.Service<IRecruitmentQueries>().GetJobAsync(job.Id))!.IsExpired);

        var cleared = await _app.Service<IJobService>().UpdateAsync(
            hr.UserId, job.Id, new UpdateJobRequest(null, null, null, null, null, ClearDeadline: true));

        Assert.Null(cleared.Value.Deadline);
        Assert.False(cleared.Value.IsExpired);
        Assert.Equal("Bao hiem", cleared.Value.Benefits);
        await _app.ApplyAsync(candidate.UserId, job.Id, cv.Id);
    }

    [Fact]
    public async Task Sua_tin_null_la_giu_nguyen_chuoi_rong_la_xoa_quyen_loi_va_han_qua_khu_bi_tu_choi()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");
        var today = new DateOnly(2026, 11, 16);
        var service = _app.Service<IJobService>();
        Assert.Equal("validation", (await service.CreateAsync(
            hr.UserId, new CreateJobRequest("T", "D", null, null, "FullTime", true, null, today.AddDays(-1)))).Error.Code);
        var job = await _app.CreateJobAsync(hr.UserId);
        var set = await _app.Service<IJobService>().UpdateAsync(
            hr.UserId, job.Id, new UpdateJobRequest(null, null, null, null, null, "Thuong Tet", today.AddDays(7)));
        Assert.Equal(today.AddDays(7), set.Value.Deadline);

        var kept = await _app.Service<IJobService>().UpdateAsync(
            hr.UserId, job.Id, new UpdateJobRequest("Moi", null, null, null, null));
        Assert.Equal("Thuong Tet", kept.Value.Benefits);
        Assert.Equal(today.AddDays(7), kept.Value.Deadline);

        var past = await _app.Service<IJobService>().UpdateAsync(
            hr.UserId, job.Id, new UpdateJobRequest(null, null, null, null, null, Deadline: today.AddDays(-1)));
        Assert.Equal("validation", past.Error.Code);

        var emptied = await _app.Service<IJobService>().UpdateAsync(
            hr.UserId, job.Id, new UpdateJobRequest(null, null, null, null, null, Benefits: ""));
        Assert.Null(emptied.Value.Benefits);
        Assert.Equal(today.AddDays(7), emptied.Value.Deadline);
    }

    [Fact]
    public async Task EmploymentType_la_bi_tu_choi()
    {
        var hr = await _app.RegisterAsync("hr@example.com", "HR");

        var result = await _app.Service<IJobService>()
            .CreateAsync(hr.UserId, new CreateJobRequest("T", "D", null, null, "Freelance", true));

        Assert.Equal("validation", result.Error.Code);
    }
}
