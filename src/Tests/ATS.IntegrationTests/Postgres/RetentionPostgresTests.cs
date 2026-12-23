using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Entities;
using ATS.AiScreening.Domain.Ports;
using ATS.Recruitment.Application.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ATS.IntegrationTests.Postgres;

/// <summary>UC-13 bang SQL that. Lop rieng = database rieng vi job sua du lieu seed.</summary>
public sealed class RetentionPostgresTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _pg;

    public RetentionPostgresTests(PostgresFixture pg) => _pg = pg;

    [Fact]
    public async Task Job_luu_tru_cat_lien_ket_nhat_ky_cham()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        var row = (await _pg.RowsAsync(
            "SELECT a.id, a.job_id, a.cv_id, c.user_id FROM recruitment.applications a " +
            "JOIN recruitment.candidates c ON c.id = a.candidate_id WHERE a.status = 'Rejected' LIMIT 1"))[0];
        var (applicationId, jobId, cvId, userId) = ((Guid)row[0], (Guid)row[1], (Guid)row[2], (Guid)row[3]);
        await _pg.ExecuteAsync(
            "UPDATE recruitment.applications SET rejected_at = now() - interval '31 days', keep_consent_at = NULL, " +
            $"anonymized_at = NULL WHERE id = '{applicationId}'");
        var result = new ScreeningResult(new Score(50), "s", [], [], "Fake");
        ScoringLogEntry Entry(ScoringKind kind, Guid? application) => ScoringLogEntry.Create(
            new ScoringContext(kind, userId, jobId, cvId, new string('a', 64), application), result, false, "m", "p", DateTimeOffset.UtcNow);
        var entries = new[] { Entry(ScoringKind.Preview, null), Entry(ScoringKind.AutoOnApply, applicationId) };
        await using (var scope = _pg.Services.CreateAsyncScope())
        {
            var log = scope.ServiceProvider.GetRequiredService<IScoringLogRepository>();
            Array.ForEach(entries, log.Add);
            await log.SaveAsync();
        }

        await using (var scope = _pg.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IRetentionService>().AnonymizeExpiredAsync();
        }

        Assert.Equal(2, await _pg.ScalarAsync(
            "SELECT count(*) FROM aiscreening.scoring_logs WHERE user_id IS NULL AND cv_id IS NULL AND application_id IS NULL " +
            $"AND anonymized_at IS NOT NULL AND id IN ('{entries[0].Id}', '{entries[1].Id}')"));
    }
}
