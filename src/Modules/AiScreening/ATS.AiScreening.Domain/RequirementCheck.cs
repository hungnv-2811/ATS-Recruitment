namespace ATS.AiScreening.Domain;

public enum RequirementStatus
{
    /// <summary>Khong thay trong CV. KHONG co nghia la ung vien khong biet.</summary>
    NotFound = 0,

    /// <summary>He thong khong du can cu de ket luan — nguoi doc CV tu xem.</summary>
    Unclear = 1,

    Met = 2,
}

/// <summary>Mot yeu cau cua tin, doi chieu voi CV.</summary>
/// <remarks>
/// Chi giu VI TRI doan trich trong van ban CV da an danh, khong giu chinh doan trich: ung vien xoa CV
/// (UC-12) hoac ho so het han (UC-13) thi trich dan mat theo, khong con ban sao noi dung CV o bang diem.
/// </remarks>
/// <param name="IsRequired">false = ky nang uu tien.</param>
/// <param name="EvidenceStart">-1 khi khong co trich dan.</param>
public sealed record RequirementCheck(
    string Requirement,
    bool IsRequired,
    RequirementStatus Status,
    int EvidenceStart = -1,
    int EvidenceLength = 0)
{
    /// <summary>Doan trich; null neu khong co hoac <paramref name="cvText"/> khong phai ban CV da doi chieu.</summary>
    public string? Quote(string cvText)
    {
        ArgumentNullException.ThrowIfNull(cvText);
        return EvidenceStart < 0 || EvidenceLength <= 0 || EvidenceStart + EvidenceLength > cvText.Length
            ? null
            : cvText.Substring(EvidenceStart, EvidenceLength);
    }
}

/// <summary>Dieu mo hinh AI NOI ve mot yeu cau — chua kiem chung.</summary>
/// <param name="Status">"met" | "unclear" | "not_found".</param>
/// <param name="Evidence">Doan mo hinh noi la chep tu CV.</param>
public sealed record RequirementClaim(string Requirement, string? Status, string? Evidence);
