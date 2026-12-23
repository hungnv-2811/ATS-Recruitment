using ATS.AiScreening.Domain.Entities;

namespace ATS.AiScreening.Domain.Ports;

/// <summary>Bang <c>screening_jobs</c> — tien do sang loc lo.</summary>
public interface IScreeningJobRepository
{
    Task<ScreeningJob?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Lo moi nhat cua mot tin — UI noi lai thanh tien do sau khi roi trang.</summary>
    Task<ScreeningJob?> GetLatestByJobAsync(Guid jobId, CancellationToken ct = default);

    Task AddAsync(ScreeningJob job, CancellationToken ct = default);

    /// <summary>
    /// Ghi nhan mot ho so da xu ly xong trong lo va cong tien do, tu chuyen Done khi du TargetCount.
    /// Goi lai cho CUNG ho so la vo hai: moi ho so chi duoc dem mot lan (NFR-08). Tren PostgreSQL la mot
    /// cau lenh nguyen tu, nen nhieu worker chay song song khong mat dem va khong dem lap.
    /// </summary>
    Task RecordResultAsync(Guid id, Guid applicationId, bool succeeded, CancellationToken ct = default);

    /// <summary>Ho so nay da duoc dem trong lo chua.</summary>
    Task<bool> IsRecordedAsync(Guid id, Guid applicationId, CancellationToken ct = default);
}
