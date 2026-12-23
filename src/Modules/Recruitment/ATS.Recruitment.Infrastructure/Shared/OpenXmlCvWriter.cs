using System.Globalization;
using ATS.Recruitment.Domain;
using ATS.Recruitment.Domain.Ports;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ATS.Recruitment.Infrastructure.Shared;

/// <summary>CV DOCX tieng Viet, kho A4, moi dong mot doan van (extractor chi tach dong theo doan).</summary>
/// <remarks>
/// NHAN o phan lien he la mot phan cua viec an danh: SimpleAnonymizer go ho ten, dia chi, ngay sinh
/// chac chan nho "Họ và tên:", "Địa chỉ:", "Ngày sinh:" dung dau doan chua TRON gia tri.
/// Doi nhan thi chay lai test tao CV.
/// </remarks>
public sealed class OpenXmlCvWriter : ICvDocumentWriter
{
    public byte[] WriteDocx(CvForm cv)
    {
        ArgumentNullException.ThrowIfNull(cv);
        var body = new Body();

        void Line(string? text, bool bold = false, int halfPoints = 22)
        {
            var properties = new RunProperties();
            if (bold)
            {
                properties.Append(new Bold());
            }

            properties.Append(new FontSize { Val = halfPoints.ToString(CultureInfo.InvariantCulture) });
            body.Append(new Paragraph(new Run(properties, new Text(text ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve })));
        }

        void Field(string label, string? value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                Line($"{label}: {value}");
            }
        }

        void Paragraphs(string? value)
        {
            foreach (var line in (value ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                Line(line);
            }
        }

        void Section(string title) => Line(title, bold: true, halfPoints: 28);

        Line($"Họ và tên: {cv.FullName}", bold: true, halfPoints: 32);
        Field("Email", cv.Email);
        Field("Điện thoại", cv.Phone);
        Field("Địa chỉ", cv.Address);
        Field("Ngày sinh", cv.DateOfBirth?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));

        if (!string.IsNullOrEmpty(cv.Objective))
        {
            Section("Mục tiêu nghề nghiệp");
            Paragraphs(cv.Objective);
        }

        if (cv.Education is { Count: > 0 })
        {
            Section("Học vấn");
            foreach (var education in cv.Education)
            {
                Line(education!.School, bold: true);
                Field("Chuyên ngành", education.Major);
                Field("Thời gian", education.Period);
                Paragraphs(education.Description);
            }
        }

        if (cv.Experience is { Count: > 0 })
        {
            Section("Kinh nghiệm làm việc");
            foreach (var experience in cv.Experience)
            {
                Line($"{experience!.Position} - {experience.Company}", bold: true);
                Field("Thời gian", experience.Period);
                Paragraphs(experience.Description);
            }
        }

        if (!string.IsNullOrEmpty(cv.Skills))
        {
            Section("Kỹ năng");
            Paragraphs(cv.Skills);
        }

        if (!string.IsNullOrEmpty(cv.Certificates))
        {
            Section("Chứng chỉ");
            Paragraphs(cv.Certificates);
        }

        body.Append(new SectionProperties(
            new PageSize { Width = 11906, Height = 16838 },
            new PageMargin { Top = 1134, Bottom = 1134, Left = 1134U, Right = 1134U }));

        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            document.AddMainDocumentPart().Document = new Document(body);
        }

        return stream.ToArray();
    }
}
