using System.Globalization;
using System.Text.RegularExpressions;
using ATS.AiScreening.Domain.Industry;

namespace ATS.AiScreening.Domain.Services;

/// <summary>
/// Cua vao danh muc ky nang cua Industry Pack DANG BAT + cac phep so khop van ban dung chung.
/// Logic thuan, khong I/O.
/// </summary>
/// <remarks>
/// <para>
/// Dung o ba cho: <see cref="SimpleAnonymizer"/> trich <c>AnonymizedCv.Skills</c>, phan tich JD
/// thanh <c>RequiredSkills</c>, va <c>KeywordScoringAdapter</c> dem ky nang khop. Chung MOT bo so
/// khop nen ba cho khong bao gio lech nhau (vd "C#" khop o CV nhung khong khop o JD).
/// </para>
/// <para>
/// ADR-4: danh muc khong con viet cung o day ma nam trong <c>Industry/Packs/{id}.json</c>. Mac dinh la
/// pack "it" (giu dung danh sach cu). Host chon pack MOT lan luc khoi dong bang <see cref="Activate"/>
/// (cau hinh <c>Ai:Industry</c>); api va worker phai dat giong nhau — nhu <c>AiProvider</c>.
/// </para>
/// </remarks>
public static partial class SkillCatalog
{
    private static SkillVocabulary _current = new(IndustryPacks.Load(IndustryPack.DefaultId));

    /// <summary>Pack dang bat cho ca tien trinh.</summary>
    public static IndustryPack ActivePack => Volatile.Read(ref _current).Pack;

    /// <summary>Ten chuan cua moi ky nang trong danh muc cua pack dang bat.</summary>
    public static IReadOnlyList<string> KnownSkills => Volatile.Read(ref _current).KnownSkills;

    /// <summary>
    /// Bat pack cho ca tien trinh. Chi goi luc khoi dong host (AiScreeningModule) — KHONG goi trong test
    /// (test chay song song); test pack khac dung <c>new SkillVocabulary(pack)</c>.
    /// </summary>
    public static void Activate(IndustryPack pack)
    {
        ArgumentNullException.ThrowIfNull(pack);
        Volatile.Write(ref _current, new SkillVocabulary(pack));
    }

    /// <inheritdoc cref="SkillVocabulary.ExtractKnownSkills"/>
    public static IReadOnlyList<string> ExtractKnownSkills(string text) => Volatile.Read(ref _current).ExtractKnownSkills(text);

    /// <inheritdoc cref="SkillVocabulary.Mentions"/>
    public static bool Mentions(string text, string skill) => Volatile.Read(ref _current).Mentions(text, skill);

    /// <inheritdoc cref="SkillVocabulary.CountMentions"/>
    public static int CountMentions(string text, string skill) => Volatile.Read(ref _current).CountMentions(text, skill);

    /// <inheritdoc cref="SkillVocabulary.Canonicalize"/>
    public static string Canonicalize(string skill) => Volatile.Read(ref _current).Canonicalize(skill);

    /// <summary>So khop "nguyen tu": khong khop "Java" trong "JavaScript", khong khop ".NET" trong "ASP.NET".</summary>
    public static bool ContainsTerm(string text, string term, bool caseSensitive)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(term))
        {
            return false;
        }

        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var start = 0;
        while (start <= text.Length - term.Length)
        {
            var index = text.IndexOf(term, start, comparison);
            if (index < 0)
            {
                return false;
            }

            if (IsWholeTerm(text, index, term.Length))
            {
                return true;
            }

            start = index + 1;
        }

        return false;
    }

    /// <summary>So lan <paramref name="term"/> xuat hien nguyen tu (khong dem "Java" trong "JavaScript").</summary>
    public static int CountTerm(string text, string term, bool caseSensitive)
    {
        ArgumentNullException.ThrowIfNull(text);
        return string.IsNullOrWhiteSpace(term) ? 0 : WholeTermIndexes(text, term, caseSensitive).Count();
    }

    internal static IEnumerable<int> WholeTermIndexes(string text, string term, bool caseSensitive)
    {
        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var start = 0;
        while (start <= text.Length - term.Length)
        {
            var index = text.IndexOf(term, start, comparison);
            if (index < 0)
            {
                yield break;
            }

            if (IsWholeTerm(text, index, term.Length))
            {
                yield return index;
                start = index + term.Length;
            }
            else
            {
                start = index + 1;
            }
        }
    }

    private static bool IsWholeTerm(string text, int index, int length)
    {
        var end = index + length;
        var beforeOk = index == 0 || !IsWordChar(text[index - 1]);
        var afterOk = end >= text.Length || !(IsWordChar(text[end]) || text[end] is '#' or '+');
        return beforeOk && afterOk;
    }

    /// <summary>
    /// So lan ky nang <paramref name="skill"/> xuat hien trong <paramref name="text"/>, tinh ca ten goi khac.
    /// Moi vi tri trong van ban chi dem mot lan: "Node.js" khong bi dem them mot lan cho alias "Node".
    /// Dung de phat hien CV nhoi tu khoa.
    /// </summary>
    public static int CountMentions(string text, string skill)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(skill);

        var entry = Find(skill);
        if (entry is null)
        {
            return CountTerm(text, skill.Trim(), caseSensitive: false);
        }

        var comparer = entry.CaseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
        var claimed = new List<(int Start, int End)>();

        // Alias dai truoc: "ASP.NET Core" chiem cho truoc khi "ASP.NET" kip dem.
        foreach (var alias in entry.Aliases.Append(entry.Name).Distinct(comparer).OrderByDescending(a => a.Length))
        {
            foreach (var index in WholeTermIndexes(text, alias, entry.CaseSensitive))
            {
                var end = index + alias.Length;
                if (!claimed.Exists(c => index < c.End && end > c.Start))
                {
                    claimed.Add((index, end));
                }
            }
        }

        return claimed.Count;
    }

    /// <summary>So lan <paramref name="term"/> xuat hien nguyen tu (khong dem "Java" trong "JavaScript").</summary>
    public static int CountTerm(string text, string term, bool caseSensitive)
    {
        ArgumentNullException.ThrowIfNull(text);
        return string.IsNullOrWhiteSpace(term) ? 0 : WholeTermIndexes(text, term, caseSensitive).Count();
    }

    private static IEnumerable<int> WholeTermIndexes(string text, string term, bool caseSensitive)
    {
        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var start = 0;
        while (start <= text.Length - term.Length)
        {
            var index = text.IndexOf(term, start, comparison);
            if (index < 0)
            {
                yield break;
            }

            if (IsWholeTerm(text, index, term.Length))
            {
                yield return index;
                start = index + term.Length;
            }
            else
            {
                start = index + 1;
            }
        }
    }

    private static bool IsWholeTerm(string text, int index, int length)
    {
        var end = index + length;
        var beforeOk = index == 0 || !IsWordChar(text[index - 1]);
        var afterOk = end >= text.Length || !(IsWordChar(text[end]) || text[end] is '#' or '+');
        return beforeOk && afterOk;
    }

    /// <summary>
    /// Trich "N nam kinh nghiem" (va tu khoa cap bac: senior, junior...) tu van ban.
    /// Ket qua da chuan hoa, vd <c>"5 năm kinh nghiệm"</c>, <c>"senior"</c>.
    /// </summary>
    public static IReadOnlyList<string> ExtractExperienceKeywords(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var result = new List<string>();
        foreach (Match match in YearsRegex().Matches(text))
        {
            var years = int.Parse(match.Groups["n"].Value, CultureInfo.InvariantCulture);
            if (years is > 0 and <= 40)
            {
                result.Add(string.Create(CultureInfo.InvariantCulture, $"{years} năm kinh nghiệm"));
            }
        }

        foreach (Match match in SeniorityRegex().Matches(text))
        {
            result.Add(match.Value.ToLowerInvariant());
        }

        return result.Distinct(StringComparer.Ordinal).ToArray();
    }

    /// <summary>So nam kinh nghiem lon nhat nhac toi trong van ban (0 neu khong co).</summary>
    public static int ExtractMaxYears(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var max = 0;
        foreach (Match match in YearsRegex().Matches(text))
        {
            var years = int.Parse(match.Groups["n"].Value, CultureInfo.InvariantCulture);
            if (years is > 0 and <= 40)
            {
                max = Math.Max(max, years);
            }
        }

        return max;
    }

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    // "5 năm", "5+ năm kinh nghiệm", "3 nam", "4 years", "2 yrs". So nam phai dung truoc don vi.
    [GeneratedRegex(@"(?<![\d.,])(?<n>\d{1,2})\s*\+?\s*(?:năm|nam|years?|yrs?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex YearsRegex();

    [GeneratedRegex(@"\b(?:senior|junior|fresher|intern|middle|mid-level|lead|team lead|tech lead|principal|manager)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SeniorityRegex();
}
