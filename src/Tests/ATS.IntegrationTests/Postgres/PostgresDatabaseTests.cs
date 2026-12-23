using ATS.AiScreening.Domain.Ports;
using ATS.Identity.Application.Contracts;
using ATS.Persistence;
using ATS.Persistence.Reporting;
using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Application.Services;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Domain.Ports;
using ATS.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using JobApplication = ATS.Recruitment.Domain.Application;

namespace ATS.IntegrationTests.Postgres;

/// <summary>
/// Kiem nhung thu CHI database that moi lo ra: migration, seeder, SQL bao cao, quota nguyen tu,
/// rang buoc UNIQUE khi hai request dong thoi. Xem <see cref="PostgresFixture"/> de bat.
/// </summary>
[Trait("Category", "Postgres")]
public sealed class PostgresDatabaseTests : IClassFixture<PostgresFixture>
{
    private static readonly string[] SeededTables =
    [
        "identity.users", "recruitment.candidates", "recruitment.hr_profiles", "recruitment.jobs",
        "recruitment.cvs", "recruitment.applications", "recruitment.interviews", "recruitment.evaluations",
        "aiscreening.ai_scores", "aiscreening.ai_score_cache", "aiscreening.screening_jobs",
        "aiscreening.interview_questions",
    ];

    private readonly PostgresFixture _pg;

    public PostgresDatabaseTests(PostgresFixture pg) => _pg = pg;

    [Fact]
    public async Task Migration_ap_du_va_model_khong_con_thay_doi_chua_co_migration()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        await using var scope = _pg.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AtsDbContext>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());

        // Sua entity/config ma quen `dotnet ef migrations add` → test nay do (build van xanh).
        Assert.False(db.Database.HasPendingModelChanges(), "Model EF lech voi migration cuoi — chay dotnet ef migrations add.");

        var tables = await _pg.ScalarAsync(
            "SELECT count(*) FROM information_schema.tables WHERE table_schema IN ('identity','recruitment','aiscreening')");
        Assert.Equal(17, tables);
    }

    [Fact]
    public async Task Seeder_idempotent_chay_lan_hai_khong_them_dong_nao()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        Assert.True(_pg.FirstSeedInserted);
        var before = await CountAllAsync();

        await using var scope = _pg.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AtsDbContext>();
        var insertedAgain = await DatabaseSeeder.SeedAsync(db, cvFileRoot: null);

        Assert.False(insertedAgain);
        Assert.Equal(before, await CountAllAsync());
        Assert.True(before["recruitment.applications"] >= 30);
    }

    [Fact]
    public async Task Bao_cao_dashboard_chay_SQL_that_tren_du_lieu_seed()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        await using var scope = _pg.Services.CreateAsyncScope();
        var reports = scope.ServiceProvider.GetRequiredService<IDashboardReportService>();

        var today = Job.VietnamDate(DateTimeOffset.UtcNow);
        var all = await reports.GetDashboardAsync(hrOwnerUserId: null, today);

        Assert.Equal(await _pg.ScalarAsync("SELECT count(*) FROM recruitment.jobs"), all.TotalJobs);
        Assert.Equal(await _pg.ScalarAsync("SELECT count(*) FROM recruitment.applications"), all.TotalApplications);
        Assert.Equal(all.TotalApplications, all.ApplicationsByStatus.Values.Sum());
        Assert.NotEmpty(all.TopJobs);

        var hrId = (Guid)(await _pg.RowsAsync("SELECT hr_owner_id FROM recruitment.jobs LIMIT 1"))[0][0];
        var mine = await reports.GetDashboardAsync(hrId, today);
        Assert.InRange(mine.TotalJobs, 1, all.TotalJobs - 1);
    }

    [Fact]
    public async Task Dashboard_khong_dem_tin_qua_han_la_dang_mo_va_khong_doi_status()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        var hrId = (Guid)(await _pg.RowsAsync("SELECT hr_owner_id FROM recruitment.jobs LIMIT 1"))[0][0];
        var now = DateTimeOffset.UtcNow;
        var today = Job.VietnamDate(now);

        await using var scope = _pg.Services.CreateAsyncScope();
        var reports = scope.ServiceProvider.GetRequiredService<IDashboardReportService>();
        var db = scope.ServiceProvider.GetRequiredService<AtsDbContext>();
        var before = await reports.GetDashboardAsync(hrId, today);

        var job = Job.Create(hrId, "Tin het han dashboard", "Mo ta", "C#", "Ha Noi", EmploymentType.FullTime, publish: true, now).Value;
        Assert.True(job.SetTerms(null, today, now).IsSuccess);
        db.Add(job);
        await db.SaveChangesAsync();
        try
        {
            var lastDay = await reports.GetDashboardAsync(hrId, today);
            var dayAfter = await reports.GetDashboardAsync(hrId, today.AddDays(1));

            Assert.Equal(before.OpenJobs + 1, lastDay.OpenJobs);
            Assert.Equal(lastDay.OpenJobs - 1, dayAfter.OpenJobs);
            Assert.Equal(before.TotalJobs + 1, dayAfter.TotalJobs);
            Assert.Equal("Open", (await _pg.RowsAsync($"SELECT status FROM recruitment.jobs WHERE id = '{job.Id}'"))[0][0]);
        }
        finally
        {
            db.Remove(job);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Tin_da_luu_va_lien_quan_chay_SQL_that_va_bi_xoa_theo_du_lieu_ung_vien()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        await using var scope = _pg.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AtsDbContext>();
        var jobs = services.GetRequiredService<IJobService>();

        // Ung vien MOI: xoa du lieu khong duoc dung toi du lieu seed cua cac test khac.
        var registered = await services.GetRequiredService<IAuthService>().RegisterAsync(
            new RegisterRequest($"saved-{Guid.NewGuid():N}@pg.local", "Matkhau@123", "Ung Vien Luu Tin", "Candidate"));
        var userId = registered.Value.UserId;
        var page = (await jobs.SearchAsync(new JobSearchQuery(null, null, null))).Value;
        var jobId = page.Items[0].Id;

        Assert.True((await jobs.SaveAsync(userId, jobId)).IsSuccess);
        Assert.True((await jobs.SaveAsync(userId, jobId)).IsSuccess);
        Assert.Equal(jobId, Assert.Single((await jobs.ListSavedAsync(userId)).Value).JobId);

        var candidateId = (Guid)(await _pg.RowsAsync($"SELECT id FROM recruitment.candidates WHERE user_id = '{userId}'"))[0][0];
        await using (var second = _pg.Services.CreateAsyncScope())
        {
            var other = second.ServiceProvider.GetRequiredService<AtsDbContext>();
            other.Add(new SavedJob(candidateId, jobId, DateTimeOffset.UtcNow));
            await Assert.ThrowsAsync<DuplicateKeyException>(() => other.SaveChangesAsync());
        }

        var related = (await jobs.RelatedAsync(jobId, null, 5)).Value;
        Assert.InRange(related.Count, 1, 5);
        Assert.DoesNotContain(related, j => j.Id == jobId);

        // ORDER BY bieu thuc boolean + LIMIT phai chay that tren Postgres va dung thu tu uu tien.
        var repository = services.GetRequiredService<IJobRepository>();
        var source = (await repository.GetByIdAsync(jobId))!;
        var today = Job.VietnamDate(DateTimeOffset.UtcNow);
        var all = await repository.ListRelatedCandidatesAsync(source, today, 1000);
        var limited = await repository.ListRelatedCandidatesAsync(source, today, 3);
        Assert.Equal(3, limited.Count);
        Assert.Equal(all.Take(3).Select(j => j.Id), limited.Select(j => j.Id));
        Assert.DoesNotContain(all, j => j.Id == jobId);
        var tiers = all.Select(j =>
            (j.EmploymentType == source.EmploymentType ? 2 : 0)
            + (string.Equals(j.Location, source.Location, StringComparison.OrdinalIgnoreCase) ? 1 : 0)).ToList();
        Assert.Equal(tiers.OrderDescending(), tiers);
        Assert.True(tiers.Distinct().Count() > 1, "Du lieu seed khong du de kiem thu tu uu tien.");

        await services.GetRequiredService<CandidateDataEraser>().EraseAsync(userId);
        await db.SaveChangesAsync();
        Assert.Equal(0, await _pg.ScalarAsync($"SELECT count(*) FROM recruitment.saved_jobs WHERE candidate_id = '{candidateId}'"));
    }

    [Fact]
    public async Task Theo_doi_HR_va_anh_tin_chay_SQL_that_va_theo_doi_bi_xoa_theo_du_lieu_ung_vien()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        await using var scope = _pg.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AtsDbContext>();
        var jobs = services.GetRequiredService<IJobService>();

        var registered = await services.GetRequiredService<IAuthService>().RegisterAsync(
            new RegisterRequest($"follow-{Guid.NewGuid():N}@pg.local", "Matkhau@123", "Ung Vien Theo Doi", "Candidate"));
        var userId = registered.Value.UserId;
        var jobId = (await jobs.SearchAsync(new JobSearchQuery(null, null, null))).Value.Items[0].Id;
        var hrId = (await jobs.GetHrAsync(userId, jobId)).Value.HrId;

        Assert.True((await jobs.FollowHrAsync(userId, hrId)).IsSuccess);
        Assert.Equal(hrId, Assert.Single((await jobs.ListFollowedHrsAsync(userId)).Value).HrId);

        // IN (...) + ORDER BY + OFFSET/LIMIT chay that; chi tin Open chua qua han cua dung HR do.
        var page = (await jobs.ListFollowedHrJobsAsync(userId, 1, 100)).Value;
        var today = Job.VietnamDate(DateTimeOffset.UtcNow);
        var expected = await _pg.ScalarAsync(
            "SELECT count(*) FROM recruitment.jobs j JOIN recruitment.hr_profiles h ON h.user_id = j.hr_owner_id " +
            $"WHERE h.id = '{hrId}' AND j.status = 'Open' AND (j.deadline IS NULL OR j.deadline >= '{today:yyyy-MM-dd}')");
        Assert.Equal(expected, page.Total);
        Assert.Contains(page.Items, i => i.Job.Id == jobId);

        var candidateId = (Guid)(await _pg.RowsAsync($"SELECT id FROM recruitment.candidates WHERE user_id = '{userId}'"))[0][0];
        await using (var second = _pg.Services.CreateAsyncScope())
        {
            var other = second.ServiceProvider.GetRequiredService<AtsDbContext>();
            other.Add(new FollowedHr(candidateId, hrId, DateTimeOffset.UtcNow));
            await Assert.ThrowsAsync<DuplicateKeyException>(() => other.SaveChangesAsync());
        }

        // Cot image_path: dong seed cu la NULL; ghi va doc lai qua service.
        Assert.Equal(0, await _pg.ScalarAsync("SELECT count(*) FROM recruitment.jobs WHERE image_path IS NOT NULL"));
        var ownerId = (Guid)(await _pg.RowsAsync($"SELECT hr_owner_id FROM recruitment.jobs WHERE id = '{jobId}'"))[0][0];
        using var image = new MemoryStream(
        [
            0xFF, 0xD8, 0xFF, 0xC0, 0, 11, 8, 0, 1, 0, 1, 1, 1, 0x11, 0, // SOI + SOF0
            0xFF, 0xDA, 0, 8, 1, 1, 0, 0, 63, 0, 0x12, 0xFF, 0xD9, // SOS + du lieu + EOI
        ]);
        Assert.True((await jobs.SetImageAsync(ownerId, jobId, new UploadJobImageCommand(image.Length, image))).IsSuccess);
        var stored = (await jobs.GetImageAsync(jobId, null)).Value;
        Assert.Equal("image/jpeg", stored.ContentType);
        await stored.Content.DisposeAsync(); // Windows khong xoa duoc file dang mo.
        Assert.True((await jobs.RemoveImageAsync(ownerId, jobId)).IsSuccess);

        await services.GetRequiredService<CandidateDataEraser>().EraseAsync(userId);
        await db.SaveChangesAsync();
        Assert.Equal(0, await _pg.ScalarAsync($"SELECT count(*) FROM recruitment.followed_hrs WHERE candidate_id = '{candidateId}'"));
    }

    [Fact]
    public async Task Quota_preview_nguyen_tu_khi_goi_song_song_khong_vuot_tran()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        var userId = (Guid)(await _pg.RowsAsync("SELECT id FROM identity.users WHERE role = 'Candidate' ORDER BY email DESC LIMIT 1"))[0][0];

        // 30 request dong thoi, moi request mot scope/DbContext rieng — nhu 30 lan bam cung luc.
        var attempts = Enumerable.Range(0, 30).Select(async _ =>
        {
            await using var scope = _pg.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IAiUsageQuota>().TryConsumePreviewAsync(userId);
        });
        var results = await Task.WhenAll(attempts);

        Assert.Equal(20, results.Count(ok => ok));
        await using var check = _pg.Services.CreateAsyncScope();
        var status = await check.ServiceProvider.GetRequiredService<IAiUsageQuota>().GetStatusAsync(userId);
        Assert.Equal(0, status.PreviewRemainingToday);
    }

    [Fact]
    public async Task Rang_buoc_unique_bi_vi_pham_duoc_dich_thanh_DuplicateKeyException()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        var row = (await _pg.RowsAsync("SELECT job_id, candidate_id, cv_id FROM recruitment.applications LIMIT 1"))[0];

        await using var scope = _pg.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AtsDbContext>();
        db.Add(JobApplication.Submit((Guid)row[0], (Guid)row[1], (Guid)row[2], DateTimeOffset.UtcNow));

        var ex = await Assert.ThrowsAsync<DuplicateKeyException>(() => db.SaveChangesAsync());
        Assert.Contains("job_id", ex.ConstraintName ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Nop_don_trung_dong_thoi_chi_tao_mot_don_con_lai_409()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        // Mot ung vien + mot tin Open ma ung vien CHUA nop + mot CV cua ung vien do.
        var pick = await _pg.RowsAsync("""
            SELECT c.user_id, j.id, cv.id
            FROM recruitment.candidates c
            JOIN recruitment.cvs cv ON cv.candidate_id = c.id
            CROSS JOIN recruitment.jobs j
            WHERE j.status = 'Open'
              AND NOT EXISTS (SELECT 1 FROM recruitment.applications a WHERE a.job_id = j.id AND a.candidate_id = c.id)
            LIMIT 1
            """);
        Assert.NotEmpty(pick);
        var (userId, jobId, cvId) = ((Guid)pick[0][0], (Guid)pick[0][1], (Guid)pick[0][2]);

        var attempts = Enumerable.Range(0, 6).Select(async _ =>
        {
            await using var scope = _pg.Services.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IApplicationService>()
                .ApplyAsync(userId, new ApplyRequest(jobId, cvId));
        });
        var results = await Task.WhenAll(attempts);

        Assert.Single(results, r => r.IsSuccess);
        Assert.All(results.Where(r => r.IsFailure), r => Assert.Equal("conflict", r.Error.Code));
        Assert.Equal(1, await _pg.ScalarAsync(
            $"SELECT count(*) FROM recruitment.applications WHERE job_id = '{jobId}' AND candidate_id = (SELECT id FROM recruitment.candidates WHERE user_id = '{userId}')"));
    }

    [Fact]
    public async Task Tim_kiem_loc_tin_qua_han_bang_SQL_that()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        var hrUserId = (Guid)(await _pg.RowsAsync("SELECT hr_owner_id FROM recruitment.jobs LIMIT 1"))[0][0];
        var title = $"Han nop {Guid.NewGuid():N}";
        await using var scope = _pg.Services.CreateAsyncScope();
        var jobs = scope.ServiceProvider.GetRequiredService<IJobService>();
        var created = await jobs.CreateAsync(hrUserId, new CreateJobRequest(title, "Mo ta", "C#", "Ha Noi", "FullTime", true));
        var db = scope.ServiceProvider.GetRequiredService<AtsDbContext>();
        try
        {
            var today = Job.VietnamDate(DateTimeOffset.UtcNow);
            foreach (var (deadline, expected) in new (DateOnly?, int)[] { (null, 1), (today, 1), (today.AddDays(-1), 0) })
            {
                await db.Database.ExecuteSqlAsync(
                    $"UPDATE recruitment.jobs SET deadline = {deadline} WHERE id = {created.Value.Id}");

                Assert.Equal(expected, (await jobs.SearchAsync(new JobSearchQuery(title, null, null))).Value.Total);
            }
        }
        finally
        {
            await db.Database.ExecuteSqlAsync($"DELETE FROM recruitment.jobs WHERE id = {created.Value.Id}");
        }
    }

    private async Task<Dictionary<string, long>> CountAllAsync()
    {
        var counts = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var table in SeededTables)
        {
            counts[table] = await _pg.ScalarAsync($"SELECT count(*) FROM {table}");
        }

        return counts;
    }
}
