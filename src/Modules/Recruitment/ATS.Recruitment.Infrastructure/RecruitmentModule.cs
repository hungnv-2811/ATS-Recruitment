using ATS.Identity.Application.Ports;
using ATS.Recruitment.Application.Contracts;
using ATS.Recruitment.Application.Ports;
using ATS.Recruitment.Application.Services;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Domain.Ports;
using ATS.Recruitment.Infrastructure.Shared;
using ATS.Recruitment.Infrastructure.CrossModule;
using ATS.Recruitment.Infrastructure.Persistence;
using ATS.Recruitment.Infrastructure.Queries;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ATS.Recruitment.Infrastructure;

/// <summary>Dang ky toan bo module Recruitment (repository, service). — TV2 so huu.</summary>
public static class RecruitmentModule
{
    public static IServiceCollection AddRecruitmentModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        // Mac dinh "khong co AiScreening": TryAdd de module AiScreening (dang ky SAU trong
        // Composition Root) ghi de bang adapter that. Nho vay moi nhanh feature tu build/test
        // duoc ma khong can nhanh cua nguoi khac.
        services.TryAddScoped<IApplicationScreeningTrigger, NoOpScreeningTrigger>();
        services.TryAddScoped<IApplicationScoreReader, NoScoreReader>();
        services.TryAddScoped<ICandidateScoringLogEraser, NoOpScoringLogEraser>();

        services.TryAddSingleton(TimeProvider.System);

        // Repository (AtsDbContext dung chung, IUnitOfWork da duoc AddAtsPersistence dang ky).
        services.AddScoped<IJobRepository, JobRepository>();
        services.AddScoped<ICandidateRepository, CandidateRepository>();
        services.AddScoped<ISavedJobRepository, SavedJobRepository>();
        services.AddScoped<IHrProfileRepository, HrProfileRepository>();
        services.AddScoped<IFollowedHrRepository, FollowedHrRepository>();
        services.AddScoped<ICvRepository, CvRepository>();
        services.AddScoped<IApplicationRepository, ApplicationRepository>();
        services.AddScoped<IInterviewRepository, InterviewRepository>();
        services.AddScoped<IEvaluationRepository, EvaluationRepository>();

        // Application service cho ATS.Api.
        services.AddScoped<IJobService, JobService>();
        services.AddScoped<ICvService, CvService>();
        services.AddSingleton<ICvDocumentWriter, OpenXmlCvWriter>();
        services.AddScoped<IApplicationService, ApplicationService>();
        services.AddScoped<IInterviewService, InterviewService>();

        // UC-13: thoi han luu tru la cau hinh (QĐ-C1), mac dinh 30 ngay / 12 thang.
        services.AddSingleton(new RetentionPolicy(
            configuration.GetValue("Retention:RejectedDays", RetentionPolicy.Default.RejectedRetentionDays),
            configuration.GetValue("Retention:ConsentMonths", RetentionPolicy.Default.ConsentRetentionMonths)));
        services.AddScoped<IRetentionService, RetentionService>();

        // Cua doc cho AiScreening (contracts.md 8.2).
        services.AddScoped<IRecruitmentQueries, RecruitmentQueries>();

        // Cau noi voi Identity (chi o tang Infrastructure).
        services.AddScoped<IUserProfileProvisioner, RecruitmentProfileProvisioner>();
        services.AddScoped<IUserDirectory, IdentityUserDirectory>();
        services.AddScoped<CandidateDataEraser>();
        services.AddScoped<IUserDataEraser, RecruitmentUserDataEraser>();

        return services;
    }
}
