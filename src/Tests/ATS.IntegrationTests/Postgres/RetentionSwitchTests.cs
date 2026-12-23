extern alias worker;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using worker::ATS.Worker;
using Xunit;

namespace ATS.IntegrationTests.Postgres;

/// <summary>Cong tac cua job luu tru (Retention:Enabled): mac dinh tat va khi tat khong dung vao du lieu.</summary>
public sealed class RetentionSwitchTests : IClassFixture<PostgresFixture>
{
    private const string Fingerprint =
        "SELECT (SELECT md5(string_agg(t::text, ',' ORDER BY t.id)) FROM recruitment.applications t), " +
        "(SELECT md5(string_agg(t::text, ',' ORDER BY t.id)) FROM recruitment.cvs t)";

    private readonly PostgresFixture _pg;

    public RetentionSwitchTests(PostgresFixture pg) => _pg = pg;

    [Fact]
    public async Task Mac_dinh_tat_thi_job_dung_ngay_va_khong_mo_scope_nao()
    {
        var scopes = new CountingScopeFactory();
        using var worker = Worker(scopes, new RetentionWorkerOptions());

        await worker.StartAsync(CancellationToken.None);
        await worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(0, scopes.Count);
    }

    [Fact]
    public async Task Tat_thi_du_lieu_qua_han_con_nguyen_bat_thi_an_danh()
    {
        if (!_pg.IsAvailable)
        {
            return;
        }

        await _pg.ExecuteAsync("UPDATE recruitment.applications SET rejected_at = now() - interval '400 days' WHERE status = 'Rejected'");
        var before = (await _pg.RowsAsync(Fingerprint))[0];
        var scopes = _pg.Services.GetRequiredService<IServiceScopeFactory>();

        using (var off = Worker(scopes, new RetentionWorkerOptions()))
        {
            await off.StartAsync(CancellationToken.None);
            await off.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(10));
        }

        Assert.Equal(before, (await _pg.RowsAsync(Fingerprint))[0]);

        using var on = Worker(scopes, new RetentionWorkerOptions { Enabled = true });
        await on.StartAsync(CancellationToken.None);
        const string anonymized = "SELECT count(*) FROM recruitment.applications WHERE anonymized_at IS NOT NULL";
        for (var i = 0; i < 100 && await _pg.ScalarAsync(anonymized) == 0; i++)
        {
            await Task.Delay(100);
        }

        await on.StopAsync(CancellationToken.None);
        Assert.True(await _pg.ScalarAsync(anonymized) > 0);
    }

    private static RetentionWorker Worker(IServiceScopeFactory scopes, RetentionWorkerOptions options)
        => new(scopes, Options.Create(options), NullLogger<RetentionWorker>.Instance);

    private sealed class CountingScopeFactory : IServiceScopeFactory
    {
        public int Count { get; private set; }

        public IServiceScope CreateScope()
        {
            Count++;
            throw new InvalidOperationException("Job dang tat ma van mo scope.");
        }
    }
}
