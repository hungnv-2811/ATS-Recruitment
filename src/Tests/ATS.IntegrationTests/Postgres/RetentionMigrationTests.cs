using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Entities;
using ATS.AiScreening.Domain.Ports;
using ATS.Persistence;
using ATS.Recruitment.Application.Services;
using ATS.Recruitment.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ATS.IntegrationTests.Postgres;

/// <summary>Migration tren du lieu CU va job UC-13 chay SQL that. Lop rieng = database rieng.</summary>
public sealed class RetentionMigrationTests : IClassFixture<PostgresFixture>
{
    private const string Previous = "AddFollowedHrsAndJobImage";
    private readonly PostgresFixture _pg;

    public RetentionMigrationTests(PostgresFixture pg) => _pg = pg;

    [Fact]
    public async Task Du_lieu_cu_khong_tu_thanh_dong_y_va_retention_chay_duoc()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        await using (var scope = _pg.Services.CreateAsyncScope())
        {
            // Ha schema ve truoc migration nay (du lieu seed o lai = "du lieu cu") roi nang len lai.
            var db = scope.ServiceProvider.GetRequiredService<AtsDbContext>();
            var migrator = db.GetService<IMigrator>();
            var previous = db.Database.GetMigrations().Single(m => m.EndsWith(Previous, StringComparison.Ordinal));
            await migrator.MigrateAsync(previous);
            await migrator.MigrateAsync();
        }

        var cvs = await _pg.ScalarAsync("SELECT count(*) FROM recruitment.cvs");
        Assert.True(cvs > 0);
        Assert.Equal(cvs, await _pg.ScalarAsync("SELECT count(*) FROM recruitment.cvs WHERE consented_at IS NULL AND consent_version IS NULL"));
        var rejected = await _pg.ScalarAsync("SELECT count(*) FROM recruitment.applications WHERE status = 'Rejected'");
        Assert.True(rejected > 0);
        Assert.Equal(rejected, await _pg.ScalarAsync("SELECT count(*) FROM recruitment.applications WHERE rejected_at = updated_at"));
        Assert.Equal(0, await _pg.ScalarAsync("SELECT count(*) FROM recruitment.applications WHERE keep_consent_at IS NOT NULL"));

        // Mot nua: CV khong mac dinh de retention co file phai xoa.
        await _pg.ScalarAsync("""
            WITH x AS (UPDATE recruitment.cvs SET is_default = false
                       WHERE id IN (SELECT cv_id FROM recruitment.applications WHERE status = 'Rejected') RETURNING 1),
                 y AS (UPDATE recruitment.applications SET rejected_at = now() - interval '31 days' WHERE status = 'Rejected' RETURNING 1)
            SELECT count(*) FROM x
            """);

        // Mot dong nhat ky thuoc don sap het han: job that phai cat lien ket bang SQL that.
        var row = (await _pg.RowsAsync("""
            SELECT a.id, a.job_id, a.cv_id, c.user_id FROM recruitment.applications a
            JOIN recruitment.candidates c ON c.id = a.candidate_id WHERE a.status = 'Rejected' LIMIT 1
            """))[0];
        await using (var scope = _pg.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IScoringLogRepository>().AddAsync(ScoringLogEntry.Record(
                ScoringKind.Apply, (Guid)row[3], (Guid)row[1], (Guid)row[2], "x", false,
                new ScreeningResult(new Score(50), "s", [], [], "Fake"), "m", "p", DateTimeOffset.UtcNow,
                applicationId: (Guid)row[0]));
        }

        var dry = await RunAsync(dryRun: true);
        Assert.Equal((int)rejected, dry.Applications);
        Assert.Equal(0, await _pg.ScalarAsync("SELECT count(*) FROM recruitment.applications WHERE anonymized_at IS NOT NULL"));

        var real = await RunAsync(dryRun: false);
        Assert.Equal(dry with { DryRun = false }, real);
        Assert.Equal(rejected, await _pg.ScalarAsync("SELECT count(*) FROM recruitment.applications WHERE anonymized_at IS NOT NULL"));
        Assert.Equal(real.Cvs, (int)await _pg.ScalarAsync("SELECT count(*) FROM recruitment.cvs WHERE file_path = ''"));
        Assert.Equal(new RetentionResult(false, 0, 0, 0), await RunAsync(dryRun: false));
        Assert.Equal(1, await _pg.ScalarAsync("SELECT count(*) FROM aiscreening.scoring_logs WHERE application_id IS NULL AND user_id IS NULL AND cv_id IS NULL AND anonymized_at IS NOT NULL"));

        // Nhat ky cham: ghi va go dinh danh bang SQL that.
        var userId = Guid.NewGuid();
        await using (var scope = _pg.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IScoringLogRepository>().AddAsync(ScoringLogEntry.Record(
                ScoringKind.Preview, userId, Guid.NewGuid(), Guid.NewGuid(), "x", false,
                new ScreeningResult(new Score(50), "s", [], [], "Fake"), "m", "p", DateTimeOffset.UtcNow));
        }

        await using (var scope = _pg.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ATS.Recruitment.Application.Ports.IScoringLogAnonymizer>()
                .AnonymizeAsync(userId, [Guid.NewGuid()]);
            await scope.ServiceProvider.GetRequiredService<AtsDbContext>().SaveChangesAsync();
        }

        Assert.Equal(2, await _pg.ScalarAsync("SELECT count(*) FROM aiscreening.scoring_logs WHERE user_id IS NULL AND cv_id IS NULL AND anonymized_at IS NOT NULL"));
    }

    private async Task<RetentionResult> RunAsync(bool dryRun)
    {
        await using var scope = _pg.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<RetentionService>().RunAsync(RetentionPolicy.Default, dryRun);
    }
}
