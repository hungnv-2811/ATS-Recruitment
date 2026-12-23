using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ATS.AiScreening.Domain.Services;

/// <summary>
/// Luot thu hai cua anonymizer: gia tri PII DA NHAN RA (nhan, dong dau, ho so ung vien) bi thay o MOI vi tri,
/// ke ca viet khong dau, khac hoa thuong, dao thu tu ho ten. Thu gia tri tren van ban GOC, thay sau khi regex chay.
/// </summary>
/// <remarks>
/// Mot tu khop khi cung chu cai goc VA (khong dau hoac cung bo dau) — nen "Van An" khop "Văn An" nhung
/// khong khop "vấn an"; "Hoà" va "Hòa" la mot.
/// </remarks>
internal sealed partial class PiiSweep
{
    private const int MinJoinedLength = 8; // "nguyenvanan"; ngan hon de trung tu thuong

    private const int MaxPatterns = 100; // shortcut: moi SDT/ngay sinh la mot regex; CV that khong toi nguong nay

    private readonly Dictionary<string, List<Phrase>> _byFirstWord = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Phrase> _joined = new(StringComparer.Ordinal);
    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _patterns = new(StringComparer.Ordinal); // regex → nhan thay

    private readonly record struct Word(string Text, string Base, string Marks, int Start, int End);

    private sealed record Phrase(Word[] Words, bool CapitalizedOnly, string Placeholder);

    // Dong dau / "anh X" / "tôi là X" trung mot trong cac cum nay thi la tieu de hay chuc danh, khong phai ten.
    private static readonly Word[][] TitlePhrases =
    [
        .. new[]
        {
            "curriculum", "vitae", "resume", "developer", "engineer", "intern", "fresher", "junior", "senior", "backend",
            "frontend", "fullstack", "tester", "designer", "manager", "software", "devops", "mobile", "web", "data",
            "hồ sơ", "thông tin", "mục tiêu", "lập trình", "kỹ sư", "nhân viên", "thực tập", "sơ yếu", "kỹ năng",
            "học vấn", "kinh nghiệm", "chứng chỉ", "dự án", "công ty", "team lead", "kế toán", "kinh doanh", "giám đốc",
            "trưởng phòng", "chuyên viên", "marketing", "sales", "thiết kế", "quản lý", "bán hàng", "phát triển", "tư vấn",
            "nhân sự", "khách hàng", "văn phòng", "giao tiếp", "tiếng anh",
        }.Select(Words),
    ];

    // Chu dung ngay sau ten tren cung mot dong ("... An Giới tính: Nam").
    private static readonly HashSet<string> AfterNameLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        "giới", "gioi", "ngày", "ngay", "email", "điện", "dien", "địa", "dia", "sđt", "sdt", "phone", "address", "dob", "gender",
    };

    private static readonly HashSet<string> AddressKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "số", "so", "ngõ", "ngo", "ngách", "ngach", "hẻm", "hem", "kiệt", "kiet", "đường", "duong", "phố", "pho",
        "phường", "phuong", "xã", "quận", "quan", "huyện", "huyen", "tỉnh", "tp", "thôn", "xóm", "tổ", "ấp", "khu",
    };

    private static readonly HashSet<string> AddressSuffixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "street", "st", "road", "district", "ward", "city",
    };

    /// <summary>Bo ky tu vo hinh (zero-width, soft hyphen), surrogate le, roi gop dau (NFC) — PDF hay sinh ra ca ba.</summary>
    public static string Clean(string text)
    {
        var cleaned = InvisibleRegex().Replace(text, string.Empty);
        return cleaned.Normalize(NormalizationForm.FormC);
    }

    public static PiiSweep Collect(string text, CandidatePii? known)
    {
        var sweep = new PiiSweep();

        sweep.AddName(known?.FullName, guessed: false);
        sweep.AddAddress(known?.Address, derive: true);
        sweep.AddPhone(known?.Phone);
        sweep.AddUserName(known?.Email);
        foreach (var email in SimpleAnonymizer.Emails(text))
        {
            sweep.AddUserName(email.Value);
        }

        foreach (Match m in StrongNameRegex().Matches(text))
        {
            sweep.AddName(m.Groups["v"].Value, guessed: false);
        }

        foreach (Match m in WeakNameRegex().Matches(text).Concat(SimpleAnonymizer.IntroducedNames(text)))
        {
            sweep.AddName(m.Groups["v"].Success ? m.Groups["v"].Value : m.Groups["name"].Value, guessed: true);
        }

        var firstLine = text.TrimStart().Split('\n', 2)[0];
        var head = firstLine.Split(['|', '-', '–', ',', '•', '\t'], 2)[0].Trim();
        if (!head.Contains(':', StringComparison.Ordinal) && Words(head).All(w => char.IsUpper(w.Text[0])))
        {
            sweep.AddName(head, guessed: true);
        }

        foreach (Match m in AddressValueRegex().Matches(text))
        {
            sweep.AddAddress(m.Groups["v"].Value, derive: true);
        }

        foreach (Match m in SimpleAnonymizer.StreetAddresses(text))
        {
            sweep.AddAddress(m.Value, derive: true);
        }

        foreach (Match m in SimpleAnonymizer.AdminAreas(text))
        {
            sweep.AddAddress(m.Value, derive: false);
        }

        foreach (Match m in SimpleAnonymizer.LabelledPhones(text))
        {
            sweep.AddPhone(m.Groups["v"].Value);
        }

        foreach (Match m in SimpleAnonymizer.LabelledBirthDates(text))
        {
            sweep.AddBirthDate(m.Value);
        }

        return sweep;
    }

    public string Apply(string text)
    {
        var words = Words(text);
        var result = new StringBuilder(text.Length);
        var copied = 0;

        for (var i = 0; i < words.Length; i++)
        {
            var (length, placeholder) = LongestMatch(text, words, i);
            if (length == 0)
            {
                continue;
            }

            result.Append(text, copied, words[i].Start - copied).Append(placeholder);
            copied = words[i + length - 1].End;
            i += length - 1;
        }

        var swept = result.Append(text, copied, text.Length - copied).ToString();
        foreach (var (pattern, placeholder) in _patterns)
        {
            swept = Regex.Replace(swept, pattern, placeholder, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        return swept;
    }

    private (int Length, string Placeholder) LongestMatch(string text, Word[] words, int start)
    {
        var best = (Length: 0, Placeholder: string.Empty);
        foreach (var phrase in _byFirstWord.GetValueOrDefault(words[start].Base) ?? [])
        {
            var n = phrase.Words.Length;
            if (n > best.Length && Matches(text, words, start, phrase.Words, phrase.CapitalizedOnly))
            {
                best = (n, phrase.Placeholder);
            }
        }

        // Ten viet lien: "nguyenvanan".
        return best.Length == 0 && words[start].Marks.Length == 0 && _joined.TryGetValue(words[start].Base, out var joined)
            ? (1, joined.Placeholder)
            : best;
    }

    private static bool Matches(string text, Word[] words, int start, Word[] phrase, bool capitalizedOnly)
    {
        if (start + phrase.Length > words.Length)
        {
            return false;
        }

        var phraseHasMarks = phrase.Any(w => w.Marks.Length > 0);
        for (var k = 0; k < phrase.Length; k++)
        {
            var word = words[start + k];
            if (word.Base != phrase[k].Base
                || (phraseHasMarks && word.Marks.Length > 0 && word.Marks != phrase[k].Marks)
                || (capitalizedOnly && !char.IsUpper(word.Text[0]) && !char.IsDigit(word.Text[0]))
                || (k > 0 && !IsGap(text.AsSpan(words[start + k - 1].End, word.Start - words[start + k - 1].End))))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsGap(ReadOnlySpan<char> gap)
    {
        if (gap.Length > 4)
        {
            return false;
        }

        foreach (var c in gap)
        {
            if (!char.IsWhiteSpace(c) && c is not ('.' or ',' or '_' or '\'' or '-' or '/'))
            {
                return false;
            }
        }

        return true;
    }

    private static Word[] Words(string text) => [.. WordRegex().Matches(text).Select(m => Fold(m.Value, m.Index))];

    private static Word Fold(string word, int start)
    {
        var baseLetters = new StringBuilder(word.Length);
        var marks = new List<char>();
        foreach (var c in word.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                marks.Add(c);
            }
            else if (c is 'đ' or 'Đ')
            {
                baseLetters.Append('d');
                marks.Add('đ');
            }
            else
            {
                baseLetters.Append(char.ToLowerInvariant(c));
            }
        }

        marks.Sort();
        return new Word(word, baseLetters.ToString(), new string([.. marks]), start, start + word.Length);
    }

    /// <param name="guessed">Ten doan tu vi tri (dong dau, "anh X"): loai tieu de, chuc danh, ky nang.</param>
    private void AddName(string? value, bool guessed)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var words = Words(Clean(value)).TakeWhile(w => w.Text.All(char.IsLetter) && !AfterNameLabels.Contains(w.Text)).Take(6).ToArray();
        if (words.Length < 2)
        {
            return;
        }

        var name = string.Join(' ', words.Select(w => w.Text));
        if (SkillCatalog.KnownSkills.Contains(name, StringComparer.OrdinalIgnoreCase)
            || (guessed && (SkillCatalog.ExtractKnownSkills(name).Count > 0 || IsTitle(name, words))))
        {
            return;
        }

        var last = words[^1];
        Add("[NAME]", false, words);
        Add("[NAME]", false, [last, .. words[..^1]]);
        Add("[NAME]", false, [.. words.Reverse()]);
        if (!guessed)
        {
            // Ten goi dung mot minh chi go sau loi tu gioi thieu va khi viet hoa ("I am An", khong phai "I am an").
            var given = $"{Regex.Escape(last.Text)}|{Regex.Escape(last.Text.ToUpper(CultureInfo.InvariantCulture))}|{Capitalize(last.Base)}|{last.Base.ToUpperInvariant()}";
            AddPattern($@"(?<=\b(?:tôi là|toi la|mình là|minh la|em là|em la|gọi là|goi la|i am|i'm|my name is)\s{{1,3}})(?-i:{given})(?![\p{{L}}\p{{M}}])", "[NAME]");
        }

        if (words.Length >= 3)
        {
            // Rut gon ("Nguyễn An", "Văn An") chi khi viet hoa, de khong nuot cum tu thuong.
            Add("[NAME]", true, words[0], last);
            Add("[NAME]", true, last, words[0]);
            Add("[NAME]", true, words[^2], last);
        }
    }

    private static string Capitalize(string word) => char.ToUpperInvariant(word[0]) + word[1..];

    /// <summary>"mau.tran99" trong email hay duoc dung lai lam tai khoan GitHub/Skype.</summary>
    private void AddUserName(string? email)
    {
        var user = email?.Split('@')[0].Trim() ?? string.Empty;
        if (user.Length >= 6 && user.Any(c => char.IsDigit(c) || c is '.' or '_')
            && !SkillCatalog.KnownSkills.Contains(user, StringComparer.OrdinalIgnoreCase))
        {
            AddPattern($@"(?<![\w.]){Regex.Escape(user)}(?![\w])", "[USER]");
        }
    }

    private static bool IsTitle(string name, Word[] words)
        => TitlePhrases.Any(title => Enumerable.Range(0, words.Length).Any(i => Matches(name, Words(name), i, title, false)));

    private void AddAddress(string? value, bool derive)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Contains('@', StringComparison.Ordinal))
        {
            return;
        }

        var segments = Clean(value).Trim().TrimEnd('.', ';')
            .Split([",", ";", " - ", " – "], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var full = Words(string.Join(", ", segments));
        if (full.Length >= 2)
        {
            Add("[ADDRESS]", false, full);
        }

        // Doan cuoi thuong la tinh/thanh — khong go rieng no khoi moi noi.
        foreach (var segment in segments.Length > 1 ? segments[..^1] : segments)
        {
            var words = Words(segment);
            var rest = words.SkipWhile(w => AddressKeywords.Contains(w.Text) || w.Text.Any(char.IsDigit)).ToArray();
            if (words.Length >= 2 && rest.Length > 0)
            {
                Add("[ADDRESS]", false, words);
            }

            // Tieng Anh dat tu khoa o cuoi: "Cau Giay District".
            rest = [.. rest.Reverse().SkipWhile(w => AddressSuffixes.Contains(w.Text)).Reverse()];
            if (derive && rest.Length >= 2 && rest.Length < words.Length)
            {
                Add("[ADDRESS]", true, rest);
            }
        }
    }

    private void Add(string placeholder, bool capitalizedOnly, params Word[] words)
    {
        var key = $"{placeholder}|{capitalizedOnly}|{string.Join(' ', words.Select(w => w.Base + w.Marks))}";
        if (!_seen.Add(key))
        {
            return;
        }

        var phrase = new Phrase(words, capitalizedOnly, placeholder);
        if (!_byFirstWord.TryGetValue(words[0].Base, out var list))
        {
            _byFirstWord[words[0].Base] = list = [];
        }

        list.Add(phrase);

        var joined = string.Concat(words.Select(w => w.Base));
        if (placeholder == "[NAME]" && !capitalizedOnly && joined.Length >= MinJoinedLength)
        {
            _joined[joined] = phrase;
        }
    }

    private void AddPattern(string pattern, string placeholder)
    {
        if (_patterns.Count < MaxPatterns)
        {
            _patterns[pattern] = placeholder;
        }
    }

    private void AddPhone(string? value)
    {
        var digits = new string([.. (value ?? string.Empty).Where(char.IsAsciiDigit)]);
        if (digits.Length is < 8 or > 15)
        {
            return;
        }

        static string Loose(string d) => string.Join(@"[\s.\-()]{0,3}", d.ToCharArray());

        // Cung mot so Viet Nam viet 0xxx, 84xxx hoac bo ca hai.
        var national = digits.StartsWith('0') ? digits[1..]
            : digits.StartsWith("84", StringComparison.Ordinal) ? digits[2..]
            : null;
        List<string> forms = national is { Length: >= 8 }
            ? [Loose("84" + national), Loose("0" + national), Loose(national)]
            : [Loose(digits)];
        if (national is null && value!.TrimStart('(', ' ').StartsWith('+'))
        {
            forms.AddRange(Enumerable.Range(1, 3).Where(skip => digits.Length - skip >= 8).Select(skip => Loose(digits[skip..])));
        }


        AddPattern($@"(?<!\d)\+?(?:{string.Join('|', forms)})(?!\d)", "[PHONE]");
    }

    private void AddBirthDate(string labelled)
    {
        foreach (Match m in DateRegex().Matches(labelled))
        {
            var d = int.Parse(m.Groups["d"].Value, CultureInfo.InvariantCulture);
            var month = int.Parse(m.Groups["m"].Value, CultureInfo.InvariantCulture);
            var y = m.Groups["y"].Value;
            var pattern = $@"(?<!\d)(?:0?{d}\s*[/\-.]\s*0?{month}\s*[/\-.]\s*{y}|{y}\s*[/\-.]\s*0?{month}\s*[/\-.]\s*0?{d}"
                          + $@"|0?{d}\s*(?:tháng|thang)\s*0?{month}\s*(?:năm|nam)\s*{y})(?!\d)";
            AddPattern(pattern, "[DOB]");
        }
    }

    [GeneratedRegex(@"[\p{Cf}]|[\uD800-\uDBFF](?![\uDC00-\uDFFF])|(?<![\uD800-\uDBFF])[\uDC00-\uDFFF]")]
    private static partial Regex InvisibleRegex();

    [GeneratedRegex(@"[\p{L}\p{M}\p{Nd}]+")]
    private static partial Regex WordRegex();

    [GeneratedRegex(@"(?im)\b(?:họ\s*(?:và\s*)?tên|ho\s*(?:va\s*)?ten|full\s*name)\s*[:\-]\s*(?<v>[^\r\n|,;•\t(]+)")]
    private static partial Regex StrongNameRegex();

    // "Tên:" / "Name:" chi o dau dong — "Project name: ..." khong phai ten nguoi.
    [GeneratedRegex(@"(?im)^[ \t]*(?:name|tên|ten)\s*[:\-]\s*(?<v>\p{Lu}[^\r\n|,;•\t(]+)")]
    private static partial Regex WeakNameRegex();

    // "address" tieng Anh chi o dau dong: "IP address: ..." trong mo ta khong phai dia chi nha.
    [GeneratedRegex(@"(?im)(?:\b(?:địa\s*chỉ|dia\s*chi|nơi\s*ở|noi\s*o|chỗ\s*ở|cho\s*o|thường\s*trú|thuong\s*tru|quê\s*quán|que\s*quan|hometown)|^[ \t]*(?:(?:home|current|permanent)\s+)?address)\s*[:\-]\s*(?<v>[^\r\n|•\t]+)")]
    private static partial Regex AddressValueRegex();

    [GeneratedRegex(@"(?<!\d)(?:(?<d>\d{1,2})\s*(?:[/\-.]|tháng|thang)\s*(?<m>\d{1,2})\s*(?:[/\-.]|năm|nam)\s*(?<y>(?:19|20)\d{2})|(?<y>(?:19|20)\d{2})[/\-.](?<m>\d{1,2})[/\-.](?<d>\d{1,2}))(?!\d)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DateRegex();
}
