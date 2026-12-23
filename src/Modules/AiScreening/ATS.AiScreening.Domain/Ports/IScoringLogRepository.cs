using ATS.AiScreening.Domain.Entities;

namespace ATS.AiScreening.Domain.Ports;

/// <summary>Nhat ky cham diem (FR-19). Chi ghi them.</summary>
public interface IScoringLogRepository
{
    /// <summary>Ghi va LUU ngay.</summary>
    Task AddAsync(ScoringLogEntry entry, CancellationToken ct = default);
}
