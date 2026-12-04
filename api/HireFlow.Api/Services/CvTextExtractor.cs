using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace HireFlow.Api.Services;

public class UnsupportedCvFileException(string message) : Exception(message);

public static class CvTextExtractor
{
    public const int MaxBytes = 5 * 1024 * 1024;

    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();
    private static readonly byte[] ZipSignature = "PK"u8.ToArray();

    /// <summary>Extracts plain text from a PDF or DOCX held in memory. The content, not the file name, decides the type.</summary>
    public static string Extract(byte[] file)
    {
        if (file.Length == 0) throw new UnsupportedCvFileException("The file is empty.");
        if (file.Length > MaxBytes) throw new UnsupportedCvFileException("The file is larger than 5 MB.");

        try
        {
            var text = file.AsSpan().StartsWith(PdfSignature) ? ReadPdf(file)
                : file.AsSpan().StartsWith(ZipSignature) ? ReadDocx(file)
                : throw new UnsupportedCvFileException("Only PDF and DOCX files are supported.");

            return string.IsNullOrWhiteSpace(text)
                ? throw new UnsupportedCvFileException("No text could be read. Scanned or image-only CVs are not supported.")
                : text.Trim();
        }
        catch (UnsupportedCvFileException)
        {
            throw;
        }
        catch (Exception e) when (e is InvalidDataException or OpenXmlPackageException or IOException or ArgumentException
            or InvalidOperationException or UglyToad.PdfPig.Core.PdfDocumentFormatException)
        {
            throw new UnsupportedCvFileException("The file could not be read. It may be damaged or password protected.");
        }
    }

    private static string ReadPdf(byte[] file)
    {
        using var pdf = PdfDocument.Open(file);
        return string.Join("\n", pdf.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));
    }

    private static string ReadDocx(byte[] file)
    {
        using var stream = new MemoryStream(file);
        using var docx = WordprocessingDocument.Open(stream, false);
        var body = docx.MainDocumentPart?.Document?.Body;
        if (body is null) throw new UnsupportedCvFileException("Only PDF and DOCX files are supported.");
        return string.Join("\n", body.Descendants<Paragraph>().Select(p => p.InnerText));
    }
}
