namespace TermalKamera.Application.Interfaces;

public interface IPdfProcessor
{
    /// <summary>
    /// Processes all pages of a PDF file.
    /// Returns a result per page that contains thermal data.
    /// </summary>
    Task<List<PdfPageResult>> ProcessAsync(string pdfPath, string machine, string equipment, string zone, CancellationToken ct = default);
}

public record PdfPageResult(
    int PageIndex,
    double MaxTemp,
    double MinTemp,
    DateTime CapturedAt,
    string? SavedImagePath   // null if no suitable image found on this page
);
