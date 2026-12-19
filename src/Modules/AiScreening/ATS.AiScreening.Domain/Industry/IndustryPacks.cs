using System.Reflection;
using System.Text.Json;

namespace ATS.AiScreening.Domain.Industry;

/// <summary>
/// Danh sach Industry Pack nhung trong assembly (<c>Industry/Packs/*.json</c>).
/// </summary>
/// <remarks>
/// Doc EmbeddedResource cua chinh assembly nay — khong doc dia, khong mang, ket qua co dinh theo ban
/// build, nen van la logic thuan cua Domain. Pack tu ngoai dia (khong build lai) la viec cua phase sau.
/// </remarks>
public static class IndustryPacks
{
    private const string Prefix = "IndustryPacks.";
    private const string Suffix = ".json";

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private static readonly Assembly Self = typeof(IndustryPacks).Assembly;

    /// <summary>Id cac pack co san, theo thu tu chu cai.</summary>
    public static IReadOnlyList<string> Available { get; } = Self.GetManifestResourceNames()
        .Where(n => n.StartsWith(Prefix, StringComparison.Ordinal) && n.EndsWith(Suffix, StringComparison.Ordinal))
        .Select(n => n[Prefix.Length..^Suffix.Length])
        .Order(StringComparer.Ordinal)
        .ToArray();

    /// <exception cref="ArgumentException">Khong co pack <paramref name="id"/>, hoac file pack sai cau truc.</exception>
    public static IndustryPack Load(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        var key = id.Trim().ToLowerInvariant();

        using var stream = Self.GetManifestResourceStream(Prefix + key + Suffix)
            ?? throw new ArgumentException(
                $"Khong co Industry Pack '{id}'. Co san: {string.Join(", ", Available)}.", nameof(id));

        var pack = JsonSerializer.Deserialize<IndustryPack>(stream, Json)
            ?? throw new ArgumentException($"Industry Pack '{key}' rong.", nameof(id));

        Validate(pack, key);
        return pack with { PromptContext = pack.PromptContext ?? string.Empty };
    }

    private static void Validate(IndustryPack pack, string key)
    {
        void Fail(string why) => throw new ArgumentException($"Industry Pack '{key}' khong hop le: {why}.");

        if (!string.Equals(pack.Id, key, StringComparison.Ordinal))
        {
            Fail($"id '{pack.Id}' phai trung ten file");
        }

        if (string.IsNullOrWhiteSpace(pack.Name) || pack.Version < 1)
        {
            Fail("thieu name hoac version < 1");
        }

        if (pack.Skills is not { Count: > 0 })
        {
            Fail("chua co ky nang nao");
        }

        foreach (var skill in pack.Skills!)
        {
            if (string.IsNullOrWhiteSpace(skill.Name) || skill.Aliases is not { Count: > 0 } || skill.Aliases.Any(string.IsNullOrWhiteSpace))
            {
                Fail($"ky nang '{skill.Name}' thieu ten hoac ten goi khac");
            }
        }

        var duplicate = pack.Skills!.GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            Fail($"ky nang '{duplicate.Key}' khai bao hai lan");
        }
    }
}
