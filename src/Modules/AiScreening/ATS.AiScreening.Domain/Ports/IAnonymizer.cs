namespace ATS.AiScreening.Domain.Ports;

/// <summary>
/// An danh CV. Port NAY VA ban hien thuc cua no deu nam trong AiScreening.Domain.
/// </summary>
/// <remarks>
/// Dat o Recruitment.Domain thi module do phai tham chieu <see cref="AnonymizedCv"/>
/// cua module khac (vi pham ranh gioi module), va constructor <c>internal</c> se
/// khong bien dich duoc qua ranh gioi assembly. Xem ADR-3.
/// </remarks>
public interface IAnonymizer
{
    /// <param name="rawCvText">Van ban CV tho.</param>
    /// <param name="known">Thong tin chu CV tu ho so — bi go o moi vi tri ke ca khi CV khong gan nhan.</param>
    /// <param name="ct">Token huy.</param>
    Task<AnonymizedCv> AnonymizeAsync(string rawCvText, CandidatePii? known = null, CancellationToken ct = default);
}
