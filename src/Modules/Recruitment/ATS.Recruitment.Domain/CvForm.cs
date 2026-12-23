using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using ATS.SharedKernel;

namespace ATS.Recruitment.Domain;

public sealed record CvEducation(string? School, string? Major, string? Period, string? Description);

public sealed record CvExperience(string? Company, string? Position, string? Period, string? Description);

/// <summary>
/// Du lieu ung vien dien de may chu sinh CV. Khong luu vao DB — chi file DOCX sinh ra duoc luu nhu CV upload.
/// <c>Skills</c> va <c>Certificates</c> la chuoi nhieu dong, moi dong mot muc.
/// </summary>
public sealed partial record CvForm(
    string? Name,
    string? FullName,
    string? Email,
    string? Phone,
    string? Address,
    DateOnly? DateOfBirth,
    string? Objective,
    IReadOnlyList<CvEducation?>? Education,
    IReadOnlyList<CvExperience?>? Experience,
    string? Skills,
    string? Certificates)
{
    /// <summary>Phien ban noi dung dong y ung vien da tich (FR-23). Kiem o CvService, khong in vao CV.</summary>
    public string? ConsentVersion { get; init; }

    public const int MaxEducation = 10;
    public const int MaxExperience = 15;
    public const int MaxSkills = 50;
    public const int MaxCertificates = 20;

    private static readonly DateOnly MinDateOfBirth = new(1900, 1, 1);

    /// <summary>
    /// Kiem va chuan hoa. Thanh cong: moi chuoi khac null, da trim (NFC, xuong dong "\n"), khong muc null.
    /// Thong bao loi chi neu TEN truong, khong lap lai gia tri nguoi dung nhap.
    /// </summary>
    public Result<CvForm> Normalize(DateOnly today)
    {
        string? error = null;

        string Text(string? value, string field, int max, bool required = false, bool multiline = false)
        {
            var text = (value ?? string.Empty).Trim();
            if (!IsValidText(text, multiline))
            {
                error ??= $"{field}: co ky tu khong hop le.";
                return string.Empty;
            }

            text = text.Normalize(NormalizationForm.FormC).ReplaceLineEndings("\n");
            if (required && text.Length == 0)
            {
                error ??= $"{field}: bat buoc.";
            }
            else if (text.Length > max)
            {
                error ??= $"{field}: toi da {max} ky tu.";
            }

            return text;
        }

        string Lines(string? value, string field, int maxLines, int maxLength)
        {
            var lines = Text(value, field, maxLines * (maxLength + 1), multiline: true)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (lines.Length > maxLines)
            {
                error ??= $"{field}: toi da {maxLines} dong.";
            }
            else if (lines.Any(l => l.Length > maxLength))
            {
                error ??= $"{field}: moi dong toi da {maxLength} ky tu.";
            }

            return string.Join('\n', lines);
        }

        List<TOut> Items<TIn, TOut>(IReadOnlyList<TIn?>? items, string field, int max, Func<TIn, string, TOut> map)
            where TIn : class
        {
            var result = new List<TOut>();
            if (items?.Count > max)
            {
                error ??= $"{field}: toi da {max} muc.";
                return result;
            }

            for (var i = 0; i < (items?.Count ?? 0); i++)
            {
                if (items![i] is { } item)
                {
                    result.Add(map(item, $"{field} #{i + 1}"));
                }
                else
                {
                    error ??= $"{field} #{i + 1}: muc rong.";
                }
            }

            return result;
        }

        var normalized = new CvForm(
            Text(Name, "Ten CV", Cv.NameMaxLength, required: true),
            Text(FullName, "Ho va ten", 100, required: true),
            Text(Email, "Email", 254, required: true),
            Text(Phone, "Dien thoai", 20, required: true),
            Text(Address, "Dia chi", 200),
            DateOfBirth,
            Text(Objective, "Muc tieu", 1000, multiline: true),
            Items<CvEducation, CvEducation?>(Education, "Hoc van", MaxEducation, (e, at) => new CvEducation(
                Text(e.School, $"{at} - Truong", 200, required: true),
                Text(e.Major, $"{at} - Chuyen nganh", 200),
                Text(e.Period, $"{at} - Thoi gian", 50),
                Text(e.Description, $"{at} - Mo ta", 1000, multiline: true))),
            Items<CvExperience, CvExperience?>(Experience, "Kinh nghiem", MaxExperience, (e, at) => new CvExperience(
                Text(e.Company, $"{at} - Cong ty", 200, required: true),
                Text(e.Position, $"{at} - Vi tri", 200, required: true),
                Text(e.Period, $"{at} - Thoi gian", 50),
                Text(e.Description, $"{at} - Mo ta", 2000, multiline: true))),
            Lines(Skills, "Ky nang", MaxSkills, 100),
            Lines(Certificates, "Chung chi", MaxCertificates, 200));

        // Email va dien thoai chi nhan dang ma SimpleAnonymizer go duoc TRON VEN — dang la se lot mot phan sang AI.
        if (error is null && !EmailRegex().IsMatch(normalized.Email!))
        {
            error = "Email khong hop le (chi gom chu, so, . _ + - va @).";
        }

        if (error is null && !PhoneRegex().IsMatch(normalized.Phone!))
        {
            error = "Dien thoai phai la so Viet Nam, vi du 0912 345 678 hoac +84 912 345 678.";
        }

        if (error is null && (DateOfBirth < MinDateOfBirth || DateOfBirth > today))
        {
            error = "Ngay sinh khong hop le.";
        }

        return error is null ? normalized : Result.Failure<CvForm>(Error.Validation(error));
    }

    /// <summary>Loai ky tu XML khong chua duoc va ky tu dieu khien; truong mot dong khong duoc co xuong dong.</summary>
    private static bool IsValidText(string text, bool multiline)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsHighSurrogate(c) && i + 1 < text.Length && XmlConvert.IsXmlSurrogatePair(text[i + 1], c))
            {
                i++;
                continue;
            }

            var lineBreakOrTab = c is '\r' or '\n' or '\t' or '\u2028' or '\u2029';
            if (lineBreakOrTab ? !multiline : char.IsControl(c) || !XmlConvert.IsXmlChar(c))
            {
                return false;
            }
        }

        return true;
    }

    [GeneratedRegex(@"^[\w.+\-]+@[\w\-]+(\.[\w\-]+)+\z")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^(\(?\+?84\)?[ .\-]?|0)[0-9]([ .\-]?[0-9]){7,9}\z")]
    private static partial Regex PhoneRegex();
}
