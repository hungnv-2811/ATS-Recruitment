namespace ATS.AiScreening.Domain;

/// <summary>
/// Thong tin dinh danh DA BIET cua chu CV (lay tu ho so/tai khoan). Chi de anonymizer go no khoi CV —
/// khong bao gio gui toi port AI.
/// </summary>
public sealed record CandidatePii(
    string? FullName = null,
    string? Email = null,
    string? Phone = null,
    string? Address = null);
