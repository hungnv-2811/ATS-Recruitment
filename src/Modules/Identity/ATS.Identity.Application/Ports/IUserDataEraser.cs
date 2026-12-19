namespace ATS.Identity.Application.Ports;

/// <summary>
/// Xoa du lieu ca nhan cua mot nguoi dung o cac module NGOAI Identity (ho so, CV, ghi chu cua HR).
/// Module Recruitment hien thuc — cung kieu cau noi voi <see cref="IUserProfileProvisioner"/>.
/// </summary>
/// <remarks>
/// Hai buoc tach rieng co chu y:
/// <list type="number">
/// <item><see cref="EraseAsync"/> chi SUA entity dang duoc theo doi, KHONG SaveChanges — de
/// <c>AccountErasureService</c> luu tat ca trong MOT lan SaveChanges (mot DbContext dung chung, nen
/// hoac xoa het hoac khong xoa gi).</item>
/// <item><see cref="PurgeFilesAsync"/> xoa file tren dia SAU khi DB da luu. Lam nguoc lai thi neu
/// luu DB loi, file da mat ma DB van tro toi — giong ly do email gui ngoai transaction (tuan 8).</item>
/// </list>
/// </remarks>
public interface IUserDataEraser
{
    Task<UserDataErasure> EraseAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Co gang het muc, khong nem loi: file con sot lai chi con la byte khong ai tro toi.</summary>
    Task PurgeFilesAsync(UserDataErasure erasure, CancellationToken ct = default);
}

/// <param name="CvCount">So CV da xoa (ca CV xoa han lan CV chi xoa noi dung vi don con tro toi).</param>
/// <param name="ApplicationCount">So don da xoa ghi chu HR; trang thai don giu lai lam lich su.</param>
/// <param name="FilePaths">File CV phai xoa sau khi luu DB.</param>
public sealed record UserDataErasure(int CvCount, int ApplicationCount, IReadOnlyList<string> FilePaths)
{
    public static UserDataErasure None { get; } = new(0, 0, []);
}
