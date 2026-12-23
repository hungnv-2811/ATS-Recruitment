using ATS.Api.Auth;
using ATS.Persistence.Reporting;
using ATS.Recruitment.Domain;

namespace ATS.Api.Endpoints;

/// <summary>/api/reports/* (dashboard tuan 9) — TV1 so huu.</summary>
public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/api/reports")
            .WithTags("Reports")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Hr, Roles.Admin));

        group.MapGet("/dashboard", GetDashboardAsync)
            .WithName("GetDashboard")
            .Produces<DashboardDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/preview-outcomes", GetPreviewOutcomesAsync)
            .WithName("GetPreviewOutcomes")
            .Produces<PreviewOutcomeDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }

    /// <summary>MT1 (FR-20): xem truoc diem dan toi nop / nop CV khac / khong nop. Pham vi nhu dashboard.</summary>
    private static async Task<IResult> GetPreviewOutcomesAsync(HttpContext http, IPreviewOutcomeReport report, CancellationToken ct)
    {
        Guid? scope = http.User.GetRole() == Roles.Admin ? null : http.User.GetUserId();
        return Results.Ok(await report.GetAsync(scope, ct).ConfigureAwait(false));
    }

    /// <summary>HR: chi tin cua minh. Admin: toan he thong (contracts.md 8.3).</summary>
    private static async Task<IResult> GetDashboardAsync(
        HttpContext http,
        IDashboardReportService reports,
        TimeProvider clock,
        CancellationToken ct)
    {
        var user = http.User;
        Guid? scope = user.GetRole() == Roles.Admin ? null : user.GetUserId();

        var dashboard = await reports.GetDashboardAsync(scope, Job.VietnamDate(clock.GetUtcNow()), ct).ConfigureAwait(false);
        return Results.Ok(dashboard);
    }
}
