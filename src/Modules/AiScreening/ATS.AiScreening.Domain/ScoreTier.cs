namespace ATS.AiScreening.Domain;

/// <summary>
/// QĐ-C2 (docs/phan-tich.md muc 3.9): thu bac tang cham de chon "diem chinh thuc" cua mot cap CV–tin.
/// AI (OpenAI, hoac Fake o moi truong dev) &gt; Ngu nghia (Embedding) &gt; Tu khoa. Diem tang duoi AI la
/// TAM THOI: hien nhan "tam thoi" cho ca ung vien va HR, va duoc thay khi tang AI cham duoc.
/// </summary>
/// <remarks>
/// Ten tang trung voi <c>AdapterNames</c> (Infrastructure) — Domain khong tham chieu Infrastructure nen
/// lap lai chuoi o day; test <c>ScoreTierTests</c> giu hai ben khop nhau.
/// </remarks>
public static class ScoreTier
{
    public const int Ai = 3;
    public const int Semantic = 2;
    public const int Keyword = 1;
    public const int None = 0;

    public static int Rank(string? adapterUsed) => adapterUsed switch
    {
        "OpenAI" or "Fake" => Ai,
        "Embedding" => Semantic,
        "Keyword" => Keyword,
        _ => None,
    };

    /// <summary>Diem co nhung chua phai tang AI → tam thoi.</summary>
    public static bool IsProvisional(string? adapterUsed) => Rank(adapterUsed) is > None and < Ai;
}
