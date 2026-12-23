namespace ATS.Recruitment.Domain.Ports;

/// <summary>Sinh file CV DOCX tu form ung vien dien. Adapter: OpenXml.</summary>
public interface ICvDocumentWriter
{
    /// <param name="cv">Form DA qua <see cref="CvForm.Normalize"/>.</param>
    byte[] WriteDocx(CvForm cv);
}
