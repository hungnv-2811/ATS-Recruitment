namespace ATS.AiScreening.Domain.Industry;

/// <summary>
/// Goi tu vung cua mot nganh (ADR-4, brief v0.2 muc 3.3): danh muc ky nang + ten goi khac, va mot
/// doan ngu canh them vao prompt. Mot lan trien khai chay MOT pack, chon bang <c>Ai:Industry</c>.
/// </summary>
/// <param name="Id">Trung ten file: <c>Industry/Packs/{Id}.json</c>.</param>
/// <param name="Version">Tang khi doi danh muc/ngu canh — nam trong CacheKey cua pack khac IT.</param>
/// <param name="PromptContext">
/// Them vao dau prompt cham diem. Pack IT de RONG de prompt IT giu nguyen tung byte nhu truoc ADR-4.
/// </param>
public sealed record IndustryPack(
    string Id,
    string Name,
    int Version,
    string PromptContext,
    IReadOnlyList<IndustrySkill> Skills)
{
    public const string DefaultId = "it";

    public bool IsDefault => string.Equals(Id, DefaultId, StringComparison.Ordinal);
}

/// <param name="Name">Ten chuan, hien cho nguoi dung va dung trong RequiredSkills.</param>
/// <param name="Aliases">Ten goi khac khi so khop (co the gom chinh Name).</param>
/// <param name="CaseSensitive">Bat cho ten de nham voi tu thuong — "Go" (ngon ngu) khac "go".</param>
public sealed record IndustrySkill(string Name, IReadOnlyList<string> Aliases, bool CaseSensitive = false);
