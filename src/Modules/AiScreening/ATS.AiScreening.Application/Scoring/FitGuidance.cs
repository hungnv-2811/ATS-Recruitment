using ATS.AiScreening.Application.Contracts;
using ATS.AiScreening.Domain;
using ATS.AiScreening.Domain.Services;

namespace ATS.AiScreening.Application.Scoring;

/// <summary>
/// Huong dan doc diem cho ung vien (FR-AI-01, NC-01/NC-02 trong khao-sat-v2.md).
/// </summary>
/// <remarks>
/// <para>
/// Hai phan, deu la ham thuan (khong I/O, khong goi AI, khong tru luot):
/// </para>
/// <list type="number">
/// <item>Muc khuyen nghi theo nguong diem. Nguong 75 lay tu khuyen nghi cong khai cua Jobscan
/// ("We recommend a match rate score of 75%"), 50 la moc "khop mot nua" trong prompt scoring-v1.</item>
/// <item>Canh bao nghi nhoi tu khoa: mot ky nang cua JD lap lai qua nhieu lan, hoac tu khoa cua JD
/// chiem ti le qua cao trong CV. Day la heuristic, KHONG phai ket luan — UI chi nhac ung vien,
/// khong tru diem va khong bao gio cho HR thay.</item>
/// </list>
/// <para>
/// Tinh tren <see cref="AnonymizedCv"/> nen khong cham toi PII, va tinh lai moi lan xem (ke ca khi
/// trung cache) vi chi la phep dem chuoi.
/// </para>
/// </remarks>
public static class FitGuidance
{
    /// <summary>Tu diem nay tro len: khuyen nghi nop.</summary>
    public const int RecommendThreshold = 75;

    /// <summary>Duoi diem nay: khop it, nen bo sung truoc khi nop.</summary>
    public const int LowThreshold = 50;

    /// <summary>Mot ky nang xuat hien tu chung nay lan tro len thi nghi bi lap de lay diem.</summary>
    public const int RepeatLimit = 6;

    /// <summary>Tong so lan nhac ky nang cua JD / tong so tu cua CV, tu ti le nay tro len thi nghi nhoi.</summary>
    public const double DensityLimit = 0.15;

    /// <summary>CV qua ngan thi ti le khong co y nghia (3 tu "C# Docker SQL" la 100%) — bo qua kiem tra ti le.</summary>
    public const int MinWordsForDensity = 80;

    public static FitGuidanceDto Evaluate(int score, AnonymizedCv cv, JobRequirement jd)
    {
        ArgumentNullException.ThrowIfNull(cv);
        ArgumentNullException.ThrowIfNull(jd);

        var level = score >= RecommendThreshold ? FitLevels.Strong
            : score >= LowThreshold ? FitLevels.Partial
            : FitLevels.Low;

        var skills = jd.RequiredSkills
            .Concat(jd.NiceToHaveSkills)
            .Select(SkillCatalog.Canonicalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var counts = skills
            .Select(skill => (Skill: skill, Count: SkillCatalog.CountMentions(cv.Text, skill)))
            .Where(x => x.Count > 0)
            .ToArray();

        var repeated = counts
            .Where(x => x.Count >= RepeatLimit)
            .OrderByDescending(x => x.Count)
            .Select(x => x.Skill)
            .ToArray();

        var words = CountWords(cv.Text);
        var density = words == 0 ? 0 : (double)counts.Sum(x => x.Count) / words;
        var tooDense = words >= MinWordsForDensity && density >= DensityLimit;

        return new FitGuidanceDto(
            level,
            RecommendThreshold,
            KeywordStuffingSuspected: repeated.Length > 0 || tooDense,
            RepeatedSkills: repeated);
    }

    private static int CountWords(string text)
        => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
}

/// <summary>Gia tri cua <see cref="FitGuidanceDto.Level"/>.</summary>
public static class FitLevels
{
    /// <summary>Diem &gt;= 75: khuyen nghi nop.</summary>
    public const string Strong = "Strong";

    /// <summary>50–74: khop mot phan, nen xem phan "Con thieu" truoc khi nop.</summary>
    public const string Partial = "Partial";

    /// <summary>Duoi 50: khop it.</summary>
    public const string Low = "Low";
}
