using System.Security.Cryptography;
using ATS.Identity.Application.Contracts;
using ATS.Identity.Application.Ports;
using ATS.Identity.Domain;
using ATS.Identity.Domain.Ports;
using ATS.SharedKernel;
using Microsoft.Extensions.Logging;

namespace ATS.Identity.Application;

/// <summary>
/// UC-12: ung vien tu xoa tai khoan va du lieu ca nhan — NC-12, quyen xoa du lieu cua chu the
/// theo Luat Bao ve du lieu ca nhan va Nghi dinh 356/2025/ND-CP (khao-sat-v2 muc 3).
/// </summary>
/// <remarks>
/// <para>
/// "Xoa" o day la XOA DU LIEU CA NHAN, khong phai xoa dong: <c>users</c> va <c>applications</c> khong
/// bao gio xoa vat ly (database-design muc 3, rang buoc 5; FK Restrict). Sau khi xoa, cac dong con lai
/// khong con tro duoc toi mot con nguoi cu the.
/// </para>
/// <para>
/// Chi tai khoan Ung vien tu xoa duoc. Tai khoan HR so huu tin tuyen dung cua to chuc — Quan tri vien
/// khoa tai khoan do (UserAdminService), khong xoa.
/// </para>
/// <para>
/// Bat buoc nhap lai mat khau: JWT bi lo (may dung chung, quen dang xuat) khong du de xoa sach
/// du lieu cua nguoi khac — hanh dong khong hoan tac duoc.
/// </para>
/// </remarks>
public sealed class AccountErasureService : IAccountErasureService
{
    private readonly IUserRepository _users;
    private readonly IPasswordResetTokenRepository _resetTokens;
    private readonly IPasswordHasher _hasher;
    private readonly IUserDataEraser _eraser;
    private readonly IUnitOfWork _uow;
    private readonly TimeProvider _clock;
    private readonly ILogger<AccountErasureService> _logger;

    public AccountErasureService(
        IUserRepository users,
        IPasswordResetTokenRepository resetTokens,
        IPasswordHasher hasher,
        IUserDataEraser eraser,
        IUnitOfWork uow,
        TimeProvider clock,
        ILogger<AccountErasureService> logger)
    {
        _users = users;
        _resetTokens = resetTokens;
        _hasher = hasher;
        _eraser = eraser;
        _uow = uow;
        _clock = clock;
        _logger = logger;
    }

    public async Task<Result<DeleteAccountResponse>> DeleteMyAccountAsync(
        Guid userId,
        DeleteAccountRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await _users.GetByIdAsync(userId, ct);
        if (user is null || user.IsErased)
        {
            return Result.Failure<DeleteAccountResponse>(Error.NotFound("Khong tim thay tai khoan."));
        }

        if (user.Role != Role.Candidate)
        {
            return Result.Failure<DeleteAccountResponse>(Error.Forbidden(
                "Chi tai khoan ung vien tu xoa duoc. Tai khoan HR/Quan tri do quan tri vien khoa."));
        }

        // 400 chu khong 401: 401 lam giao dien hieu la het phien va dang xuat nguoi dung.
        if (string.IsNullOrEmpty(request.Password) || !_hasher.Verify(request.Password, user.PasswordHash))
        {
            return Result.Failure<DeleteAccountResponse>(Error.Validation("Mat khau khong dung."));
        }

        var erasure = await _eraser.EraseAsync(user.Id, ct);

        // Mat khau moi la hash cua 32 byte ngau nhien da bo di — khong ai, ke ca he thong, biet mat khau goc.
        user.Erase(_hasher.Hash(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))));
        await _resetTokens.InvalidateAllForUserAsync(user.Id, _clock.GetUtcNow(), ct);

        await _uow.SaveChangesAsync(ct);

        await _eraser.PurgeFilesAsync(erasure, ct);

        // Log chi id va so luong — khong log email, ho ten (chinh la thu vua xoa).
        _logger.LogInformation(
            "Tai khoan {UserId} da xoa du lieu ca nhan: {CvCount} CV, {ApplicationCount} don.",
            user.Id,
            erasure.CvCount,
            erasure.ApplicationCount);

        return new DeleteAccountResponse(erasure.CvCount, erasure.ApplicationCount);
    }
}
