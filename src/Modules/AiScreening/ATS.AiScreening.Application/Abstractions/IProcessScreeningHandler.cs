using ATS.AiScreening.Domain;

namespace ATS.AiScreening.Application.Abstractions;

/// <summary>Worker goi handler nay cho moi viec lay ra tu hang doi (docs/contracts.md muc 6).</summary>
public interface IProcessScreeningHandler
{
    /// <remarks>Chay lai cung mot viec la vo hai: moi ho so chi duoc dem mot lan trong mot lo.</remarks>
    Task HandleAsync(ScreeningTask task, CancellationToken ct = default);

    /// <summary>Viec da giao lai qua nhieu lan ma khong xong: danh dau "khong cham duoc" de lo van ket thuc.</summary>
    Task GiveUpAsync(ScreeningTask task, string reason, CancellationToken ct = default);
}
