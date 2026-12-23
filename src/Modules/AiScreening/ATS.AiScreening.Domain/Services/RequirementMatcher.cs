using System.Globalization;
using System.Text.RegularExpressions;

namespace ATS.AiScreening.Domain.Services;

/// <summary>
/// Doi chieu tung yeu cau cua tin voi CV, kem doan CV lam bang chung.
/// </summary>
/// <remarks>
/// <see cref="Match"/> chi dung tu khoa. <see cref="FromClaims"/> nhan ket luan cua mo hinh nhung khong tin
/// doan trich: doan do phai co that trong CV, neu khong thi bo va ha xuong "chua ro" (mo hinh co the bia).
/// </remarks>
public static class RequirementMatcher
{
    public const int MaxQuoteLength = 160;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(200);

    /// <summary>Ten cac yeu cau, dung thu tu hien thi — cung la danh sach dua vao prompt.</summary>
    public static IReadOnlyList<(string Name, bool IsRequired)> ItemsOf(JobRequirement jd)
    {
        ArgumentNullException.ThrowIfNull(jd);

        var items = jd.RequiredSkills.Select(s => (Name: s, IsRequired: true))
            .Concat(jd.NiceToHaveSkills.Select(s => (Name: s, IsRequired: false)))
            .DistinctBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (jd.MinYearsExperience > 0)
        {
            items.Add((ExperienceName(jd), true));
        }

        return items;
    }

    public static IReadOnlyList<RequirementCheck> Match(AnonymizedCv cv, JobRequirement jd)
    {
        ArgumentNullException.ThrowIfNull(cv);
        return ItemsOf(jd).Select(i => MatchOne(cv, jd, i.Name, i.IsRequired)).ToArray();
    }

    public static IReadOnlyList<RequirementCheck> FromClaims(IReadOnlyList<RequirementClaim> claims, AnonymizedCv cv, JobRequirement jd)
    {
        ArgumentNullException.ThrowIfNull(claims);
        ArgumentNullException.ThrowIfNull(cv);

        return ItemsOf(jd)
            .Select(item =>
            {
                var byKeyword = MatchOne(cv, jd, item.Name, item.IsRequired);
                var claim = claims.FirstOrDefault(c => string.Equals(c.Requirement?.Trim(), item.Name, StringComparison.OrdinalIgnoreCase));
                if (claim is null)
                {
                    return byKeyword;
                }

                var quote = Locate(cv.Text, claim.Evidence);
                return claim.Status?.Trim().ToLowerInvariant() switch
                {
                    "met" when quote is { } q => new RequirementCheck(item.Name, item.IsRequired, RequirementStatus.Met, q.Start, q.Length),
                    "met" when byKeyword.Status == RequirementStatus.Met => byKeyword,
                    "not_found" => new RequirementCheck(item.Name, item.IsRequired, RequirementStatus.NotFound),
                    _ => new RequirementCheck(item.Name, item.IsRequired, RequirementStatus.Unclear, quote?.Start ?? -1, quote?.Length ?? 0),
                };
            })
            .ToArray();
    }

    private static string ExperienceName(JobRequirement jd)
        => string.Create(CultureInfo.InvariantCulture, $"Từ {jd.MinYearsExperience} năm kinh nghiệm");

    private static RequirementCheck MatchOne(AnonymizedCv cv, JobRequirement jd, string name, bool isRequired)
    {
        if (jd.MinYearsExperience > 0 && name == ExperienceName(jd))
        {
            return MatchYears(cv, jd, name);
        }

        // Nhieu cho nhac toi ky nang: uu tien cau mo ta viec da lam hon dong liet ke "C#, Docker, Git, ...".
        var best = SkillCatalog.FindMentions(cv.Text, name)
            .Select(m => Segment(cv.Text, m.Start, m.Length))
            .OrderBy(s => cv.Text.AsSpan(s.Start, s.Length).Count(','))
            .ThenBy(s => s.Start)
            .Cast<(int Start, int Length)?>()
            .FirstOrDefault();
        if (best is { } quote)
        {
            return new RequirementCheck(name, isRequired, RequirementStatus.Met, quote.Start, quote.Length);
        }

        if (cv.Skills.Contains(SkillCatalog.Canonicalize(name), StringComparer.OrdinalIgnoreCase))
        {
            return new RequirementCheck(name, isRequired, RequirementStatus.Met);
        }

        // Yeu cau viet tu do ("giao tiep tot"): so tu khoa khong du de noi la khong co.
        var known = SkillCatalog.KnownSkills.Contains(SkillCatalog.Canonicalize(name), StringComparer.OrdinalIgnoreCase);
        return new RequirementCheck(name, isRequired, known ? RequirementStatus.NotFound : RequirementStatus.Unclear);
    }

    private static RequirementCheck MatchYears(AnonymizedCv cv, JobRequirement jd, string name)
    {
        if (SkillCatalog.FindMaxYears(cv.Text) is not { } found)
        {
            return new RequirementCheck(name, true, RequirementStatus.Unclear);
        }

        var quote = Segment(cv.Text, found.Start, found.Length);
        var status = found.Years >= jd.MinYearsExperience ? RequirementStatus.Met : RequirementStatus.NotFound;
        return new RequirementCheck(name, true, status, quote.Start, quote.Length);
    }

    /// <summary>Tim doan mo hinh trich trong CV, bo qua khac biet hoa thuong va khoang trang.</summary>
    private static (int Start, int Length)? Locate(string text, string? evidence)
    {
        var words = (evidence ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0 || evidence!.Length > 400 || words.Sum(w => w.Length) < 2)
        {
            return null;
        }

        var match = Regex.Match(text, string.Join(@"\s+", words.Select(Regex.Escape)), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeout);
        return match.Success ? (match.Index, Math.Min(match.Length, MaxQuoteLength)) : null;
    }

    /// <summary>Cau (hoac dong) chua vi tri do, cat con toi da <see cref="MaxQuoteLength"/> ky tu quanh no.</summary>
    private static (int Start, int Length) Segment(string text, int index, int length)
    {
        var start = index;
        while (start > 0 && !IsBreak(text, start - 1))
        {
            start--;
        }

        var end = index + length;
        while (end < text.Length && !IsBreak(text, end))
        {
            end++;
        }

        if (end - start > MaxQuoteLength)
        {
            var margin = Math.Max(0, (MaxQuoteLength - length) / 2);
            var from = Math.Max(start, index - margin);
            var to = Math.Min(end, from + Math.Max(MaxQuoteLength, length));
            while (from > start && from < index && !char.IsWhiteSpace(text[from - 1]))
            {
                from++;
            }

            while (to < end && to > index + length && !char.IsWhiteSpace(text[to]))
            {
                to--;
            }

            (start, end) = (from, to);
        }

        while (start < index && (char.IsWhiteSpace(text[start]) || text[start] is '-' or '•' or '*'))
        {
            start++;
        }

        while (end > index + length && char.IsWhiteSpace(text[end - 1]))
        {
            end--;
        }

        return (start, end - start);
    }

    private static bool IsBreak(string text, int i)
        => text[i] is '\n' or '\r' or '•'
           || (text[i] is '.' or ';' && (i + 1 == text.Length || char.IsWhiteSpace(text[i + 1])));
}
