using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ATS.AiScreening.Domain.Services;
using Xunit;
using Xunit.Abstractions;

namespace ATS.AiScreening.Tests;

/// <summary>
/// NFR-04 / QĐ-C3 / QĐ-D3: do chat luong an danh tren tap phat trien (150) va tap kiem tra (50).
/// Dinh danh co dinh dang va thuoc tinh nhay cam phai chan 100%; ten va dia chi &gt;= 90%; khong xoa nham
/// ky nang hay moc kinh nghiem. In ti le kem khoang tin cay 95% (Wilson).
/// </summary>
/// <remarks>Tap mau la TONG HOP; gioi han ghi o dau tools/experiments/anonymizer/gen_samples.py.</remarks>
public sealed class AnonymizerBenchmarkTests
{
    private static readonly string[] FormattedOrSensitive = ["email", "phone", "id", "link", "birth", "age", "gender"];

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ITestOutputHelper _output;

    public AnonymizerBenchmarkTests(ITestOutputHelper output) => _output = output;

    private sealed record Pii(string Kind, string[] Parts);

    private sealed record Sample(string Id, string Cv, Pii[] Pii, string[] Keep);

    [Theory]
    [InlineData("dev", 150)]
    [InlineData("heldout", 50)]
    [InlineData("heldout2", 50)]
    public async Task Dat_nguong_NFR04(string set, int expectedCount)
    {
        var lines = await File.ReadAllLinesAsync(Path.Combine(AppContext.BaseDirectory, "Data", $"anonymizer-{set}.jsonl"));
        var samples = lines.Where(l => l.Length > 0).Select(l => JsonSerializer.Deserialize<Sample>(l, Json)!).ToList();
        Assert.Equal(expectedCount, samples.Count);

        var anonymizer = new SimpleAnonymizer();
        var blocked = new SortedDictionary<string, (int Hit, int Total)>(StringComparer.Ordinal);
        var problems = new List<string>();
        var lost = 0;
        foreach (var sample in samples)
        {
            var text = (await anonymizer.AnonymizeAsync(sample.Cv)).Text;
            foreach (var pii in sample.Pii)
            {
                var leaked = pii.Parts.Where(p => ContainsWord(text, p)).ToList();
                var (hit, total) = blocked.GetValueOrDefault(pii.Kind);
                blocked[pii.Kind] = (hit + (leaked.Count == 0 ? 1 : 0), total + 1);
                problems.AddRange(leaked.Select(p => $"{sample.Id} LOT {pii.Kind}: {LineOf(text, p)}"));
            }

            foreach (var keep in sample.Keep.Where(k => !ContainsWord(text, k)))
            {
                lost++;
                problems.Add($"{sample.Id} XOA NHAM: {LineOf(sample.Cv, keep)}");
            }
        }

        foreach (var (kind, (hit, total)) in blocked)
        {
            var (low, high) = Wilson(hit, total);
            _output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{set,-8} {kind,-8} {hit,4}/{total,-4} {100.0 * hit / total,6:0.0}%  CI95 [{100 * low:0.0}; {100 * high:0.0}]"));
        }

        _output.WriteLine($"{set,-8} xoa nham {lost}");
        problems.Take(60).ToList().ForEach(_output.WriteLine);

        var detail = string.Join(Environment.NewLine, problems.Take(20));
        Assert.All(FormattedOrSensitive, kind => Assert.True(blocked[kind].Hit == blocked[kind].Total, $"{kind}: {blocked[kind]}{Environment.NewLine}{detail}"));
        Assert.All(new[] { "name", "address" }, kind => Assert.True(blocked[kind].Hit >= 0.9 * blocked[kind].Total, $"{kind}: {blocked[kind]}{Environment.NewLine}{detail}"));
        Assert.True(lost == 0, detail);
    }

    // Ranh gioi tu chi ap o dau la chu/so: "C#" van tim duoc, "22" khong khop trong "2022".
    private static bool ContainsWord(string text, string value) => WordOf(value).IsMatch(text);

    private static Regex WordOf(string value)
        => new((char.IsLetterOrDigit(value[0]) ? @"(?<![\p{L}\p{N}])" : "")
               + Regex.Escape(value)
               + (char.IsLetterOrDigit(value[^1]) ? @"(?![\p{L}\p{N}])" : ""), RegexOptions.CultureInvariant);

    private static string LineOf(string text, string value)
        => text.Split('\n').FirstOrDefault(l => ContainsWord(l, value)) ?? value;

    private static (double Low, double High) Wilson(int hit, int n)
    {
        const double z = 1.96;
        var p = (double)hit / n;
        var center = (p + (z * z / (2 * n))) / (1 + (z * z / n));
        var half = z / (1 + (z * z / n)) * Math.Sqrt((p * (1 - p) / n) + (z * z / (4.0 * n * n)));
        return (Math.Max(0, center - half), Math.Min(1, center + half));
    }
}
