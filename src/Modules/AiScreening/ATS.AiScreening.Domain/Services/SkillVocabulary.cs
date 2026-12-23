using ATS.AiScreening.Domain.Industry;

namespace ATS.AiScreening.Domain.Services;

/// <summary>
/// Danh muc ky nang cua MOT <see cref="IndustryPack"/> + cac phep so khop dua tren danh muc.
/// </summary>
/// <remarks>
/// Code nghiep vu goi qua <see cref="SkillCatalog"/> (pack dang bat). Lop nay de tao rieng cho tung
/// pack ma KHONG doi pack dang bat — test cua pack khac IT dung cach nay, chay song song an toan.
/// </remarks>
public sealed class SkillVocabulary
{
    private readonly IndustrySkill[] _entries;

    public SkillVocabulary(IndustryPack pack)
    {
        ArgumentNullException.ThrowIfNull(pack);
        Pack = pack;
        _entries = pack.Skills.ToArray();
        KnownSkills = _entries.Select(e => e.Name).ToArray();
    }

    public IndustryPack Pack { get; }

    /// <summary>Ten chuan cua moi ky nang trong danh muc, theo thu tu khai bao.</summary>
    public IReadOnlyList<string> KnownSkills { get; }

    /// <summary>Moi ky nang trong danh muc xuat hien trong <paramref name="text"/>, theo ten chuan, khong trung.</summary>
    public IReadOnlyList<string> ExtractKnownSkills(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return _entries
            .Where(e => e.Aliases.Any(alias => SkillCatalog.ContainsTerm(text, alias, e.CaseSensitive)))
            .Select(e => e.Name)
            .ToArray();
    }

    /// <summary>
    /// Ky nang <paramref name="skill"/> (ten chuan hoac ten tu do lay tu JD) co xuat hien trong
    /// <paramref name="text"/> khong. Ky nang co trong danh muc thi so ca ten goi khac (alias).
    /// </summary>
    public bool Mentions(string text, string skill)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(skill);

        var entry = Find(skill);
        return entry is null
            ? SkillCatalog.ContainsTerm(text, skill.Trim(), caseSensitive: false)
            : entry.Aliases.Append(entry.Name).Any(alias => SkillCatalog.ContainsTerm(text, alias, entry.CaseSensitive));
    }

    /// <summary>
    /// So lan ky nang <paramref name="skill"/> xuat hien trong <paramref name="text"/>, tinh ca ten goi khac.
    /// Moi vi tri trong van ban chi dem mot lan: "Node.js" khong bi dem them mot lan cho alias "Node".
    /// </summary>
    public int CountMentions(string text, string skill) => FindMentions(text, skill).Count;

    /// <summary>Vi tri moi lan nhac toi ky nang, tinh ca ten goi khac; moi vi tri chi mot lan.</summary>
    public IReadOnlyList<(int Start, int Length)> FindMentions(string text, string skill)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(skill);

        if (string.IsNullOrWhiteSpace(skill))
        {
            return [];
        }

        var entry = Find(skill);
        if (entry is null)
        {
            var term = skill.Trim();
            return SkillCatalog.WholeTermIndexes(text, term, caseSensitive: false).Select(i => (i, term.Length)).ToArray();
        }

        var comparer = entry.CaseSensitive ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
        var claimed = new List<(int Start, int Length)>();

        // Alias dai truoc: "ASP.NET Core" chiem cho truoc khi "ASP.NET" kip dem.
        foreach (var alias in entry.Aliases.Append(entry.Name).Distinct(comparer).OrderByDescending(a => a.Length))
        {
            foreach (var index in SkillCatalog.WholeTermIndexes(text, alias, entry.CaseSensitive))
            {
                if (!claimed.Exists(c => index < c.Start + c.Length && index + alias.Length > c.Start))
                {
                    claimed.Add((index, alias.Length));
                }
            }
        }

        return claimed;
    }

    /// <summary>Ten chuan neu <paramref name="skill"/> la ten/alias co trong danh muc; nguoc lai tra lai chinh no (da trim).</summary>
    public string Canonicalize(string skill)
    {
        ArgumentNullException.ThrowIfNull(skill);
        return Find(skill)?.Name ?? skill.Trim();
    }

    private IndustrySkill? Find(string skill)
    {
        var trimmed = skill.Trim();
        return _entries.FirstOrDefault(e =>
            string.Equals(e.Name, trimmed, StringComparison.OrdinalIgnoreCase)
            || e.Aliases.Any(a => string.Equals(a, trimmed, e.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase)));
    }
}
