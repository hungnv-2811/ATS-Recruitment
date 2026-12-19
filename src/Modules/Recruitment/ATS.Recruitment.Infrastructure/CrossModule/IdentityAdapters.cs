using ATS.Identity.Application.Ports;
using ATS.Identity.Domain;
using ATS.Identity.Domain.Ports;
using ATS.Recruitment.Application.Ports;
using ATS.Recruitment.Application.Services;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Domain.Ports;

namespace ATS.Recruitment.Infrastructure.CrossModule;

/// <summary>
/// Identity → Recruitment: dang ky tai khoan Candidate/HR thi tao luon ho so nghiep vu.
/// </summary>
/// <remarks>
/// Chi Add vao DbContext dung chung, KHONG SaveChanges: AuthService luu user + ho so trong
/// cung mot SaveChanges (mot transaction).
/// </remarks>
internal sealed class RecruitmentProfileProvisioner : IUserProfileProvisioner
{
    private readonly ICandidateRepository _candidates;
    private readonly IHrProfileRepository _hrProfiles;
    private readonly TimeProvider _clock;

    public RecruitmentProfileProvisioner(ICandidateRepository candidates, IHrProfileRepository hrProfiles, TimeProvider clock)
    {
        _candidates = candidates;
        _hrProfiles = hrProfiles;
        _clock = clock;
    }

    public async Task EnsureProfileAsync(Guid userId, Role role, string fullName, CancellationToken ct = default)
    {
        switch (role)
        {
            case Role.Candidate when await _candidates.GetByUserIdAsync(userId, ct) is null:
                await _candidates.AddAsync(Candidate.Create(userId, fullName, _clock.GetUtcNow()), ct);
                break;
            case Role.Hr when await _hrProfiles.GetByUserIdAsync(userId, ct) is null:
                await _hrProfiles.AddAsync(HrProfile.Create(userId, fullName), ct);
                break;
            default:
                // Admin khong co ho so nghiep vu; da co ho so thi bo qua (idempotent).
                break;
        }
    }
}

/// <summary>Recruitment → Identity: lay email dang nhap cua user (gui loi moi phong van).</summary>
internal sealed class IdentityUserDirectory : IUserDirectory
{
    private readonly IUserRepository _users;

    public IdentityUserDirectory(IUserRepository users) => _users = users;

    // Tai khoan da xoa du lieu (UC-12): email chi la gia tri thay the "deleted-...@erased.invalid",
    // tra null de HR khong thay mot dia chi trong nhu that.
    public async Task<string?> GetEmailAsync(Guid userId, CancellationToken ct = default)
        => await _users.GetByIdAsync(userId, ct) is { IsErased: false } user ? user.Email : null;
}

/// <summary>Cau noi UC-12: Identity yeu cau xoa du lieu ca nhan, Recruitment lam phan cua minh.</summary>
internal sealed class RecruitmentUserDataEraser : IUserDataEraser
{
    private readonly CandidateDataEraser _eraser;

    public RecruitmentUserDataEraser(CandidateDataEraser eraser) => _eraser = eraser;

    public async Task<UserDataErasure> EraseAsync(Guid userId, CancellationToken ct = default)
    {
        var result = await _eraser.EraseAsync(userId, ct);
        return new UserDataErasure(result.CvCount, result.ApplicationCount, result.FilePaths);
    }

    public Task PurgeFilesAsync(UserDataErasure erasure, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(erasure);
        return _eraser.PurgeFilesAsync(erasure.FilePaths, ct);
    }
}
