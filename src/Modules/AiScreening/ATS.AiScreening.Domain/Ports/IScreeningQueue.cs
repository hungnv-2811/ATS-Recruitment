namespace ATS.AiScreening.Domain.Ports;

/// <summary>Mot lan GIAO viec. Chua <see cref="IScreeningQueue.AckAsync"/> thi viec van con trong hang doi.</summary>
/// <param name="Receipt">Ma cua lan giao, chi hang doi hieu (Redis Streams: id cua message).</param>
/// <param name="Attempt">Lan giao thu may (1 = lan dau). Lon hon 1 = Worker truoc da bo do.</param>
public sealed record ScreeningDelivery(ScreeningTask Task, string Receipt, int Attempt);

/// <summary>
/// Hang doi sang loc AI, giao IT NHAT mot lan (NFR-08, QĐ-D7). Adapter that dung Redis Streams (ADR-2).
/// </summary>
/// <remarks>
/// Lay viec KHONG lam mat viec: Worker chet giua chung thi viec chua xac nhan duoc giao lai cho Worker
/// khac sau mot khoang cho. He qua: nguoi xu ly phai chiu duoc viec lap (xem <c>ScreeningJobItem</c>).
/// </remarks>
public interface IScreeningQueue
{
    Task EnqueueAsync(ScreeningTask task, CancellationToken ct = default);

    /// <summary>Viec bi bo do qua han truoc, roi toi viec moi; null neu khong co viec.</summary>
    Task<ScreeningDelivery?> ReceiveAsync(CancellationToken ct = default);

    /// <summary>Xac nhan da lam xong — viec bien mat khoi hang doi.</summary>
    Task AckAsync(ScreeningDelivery delivery, CancellationToken ct = default);
}
