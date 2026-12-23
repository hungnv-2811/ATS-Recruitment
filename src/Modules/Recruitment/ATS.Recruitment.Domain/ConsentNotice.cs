namespace ATS.Recruitment.Domain;

/// <summary>
/// Phien ban noi dung dong y (FR-23). Loi van nam o ATS.Web (<c>ConsentText</c>): doi loi van thi doi phien ban
/// o CA HAI cho, neu khong may chu khong chung minh duoc ung vien da doc noi dung nao.
/// </summary>
public static class ConsentNotice
{
    public const string CvProcessingVersion = "cv-2026-12";

    public const string KeepProfileVersion = "keep-12m-2026-12";

    public const string CvConsentRequired =
        "Ban can dong y voi noi dung xu ly du lieu hien hanh (FR-23) thi moi luu duoc CV.";
}
