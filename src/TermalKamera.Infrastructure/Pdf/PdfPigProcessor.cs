using System.Text.RegularExpressions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using TermalKamera.Application.Interfaces;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace TermalKamera.Infrastructure.Pdf;

public class PdfPigProcessor : IPdfProcessor
{
    // Turkish thermal report text patterns
    private static readonly Regex MaxTempRx = new(
        @"s[ıi]cak\s*nokta[:\s]*([0-9]+[.,][0-9]+|[0-9]+)\s*°?\s*C",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex MinTempRx = new(
        @"so[gğ]uk\s*nokta[:\s]*([0-9]+[.,][0-9]+|[0-9]+)\s*°?\s*C",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Fallback: also match plain number °C patterns like "204,5 °C"
    private static readonly Regex TempFallbackRx = new(
        @"([0-9]+[.,][0-9]+|[0-9]{2,3})\s*°\s*C",
        RegexOptions.Compiled);

    private static readonly Regex DateRx = new(
        @"(\d{2}[./\-]\d{2}[./\-]\d{4})",
        RegexOptions.Compiled);

    // Images smaller than this in points are logos/icons — skip them
    private const double MinImageDimension = 100.0;

    public Task<List<PdfPageResult>> ProcessAsync(
        string pdfPath, string machine, string equipment, string zone,
        CancellationToken ct = default)
    {
        var results = new List<PdfPageResult>();

        using var doc = PdfDocument.Open(pdfPath, new ParsingOptions { UseLenientParsing = true });

        int pageIndex = 0;
        foreach (var page in doc.GetPages())
        {
            if (ct.IsCancellationRequested) break;

            var text = page.Text;

            double maxTemp = ExtractTemp(MaxTempRx, text);
            double minTemp = ExtractTemp(MinTempRx, text);

            // Fallback: use first two numbers if named patterns not matched
            if (maxTemp <= 0 || minTemp <= 0)
            {
                var temps = ExtractFallbackTemps(text);
                if (maxTemp <= 0 && temps.Count > 0) maxTemp = temps.Max();
                if (minTemp <= 0 && temps.Count > 1) minTemp = temps.Min();
            }

            // Skip pages with no temperature data at all
            if (maxTemp <= 0 && minTemp <= 0)
            {
                pageIndex++;
                continue;
            }

            var capturedAt = ExtractDate(text);
            string? imagePath = TrySaveFirstLargeImage(page, pdfPath, pageIndex);

            results.Add(new PdfPageResult(pageIndex, maxTemp, minTemp, capturedAt, imagePath));
            pageIndex++;
        }

        return Task.FromResult(results);
    }

    private static double ExtractTemp(Regex rx, string text)
    {
        var m = rx.Match(text);
        if (!m.Success) return 0;
        var raw = m.Groups[1].Value.Replace(',', '.');
        return double.TryParse(raw, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out double val) ? val : 0;
    }

    private static List<double> ExtractFallbackTemps(string text)
    {
        return TempFallbackRx.Matches(text)
            .Select(m =>
            {
                var raw = m.Groups[1].Value.Replace(',', '.');
                return double.TryParse(raw, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out double v) ? v : 0;
            })
            .Where(v => v > 0)
            .ToList();
    }

    private static DateTime ExtractDate(string text)
    {
        var m = DateRx.Match(text);
        if (!m.Success) return DateTime.Now;

        var raw = m.Groups[1].Value.Replace('-', '/').Replace('.', '/');
        if (DateTime.TryParseExact(raw, "dd/MM/yyyy",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var dt))
            return dt;

        return DateTime.Now;
    }

    private static string? TrySaveFirstLargeImage(Page page, string pdfPath, int pageIndex)
    {
        try
        {
            foreach (var pdfImage in page.GetImages())
            {
                // Use Bounds (page points) for size filtering — excludes small logos
                var bounds = pdfImage.Bounds;
                if (bounds.Width < MinImageDimension || bounds.Height < MinImageDimension)
                    continue;

                byte[]? rawBytes = null;

                // Try PNG export first
                if (pdfImage.TryGetPng(out var pngBytes) && pngBytes?.Length > 0)
                {
                    rawBytes = pngBytes;
                }
                else
                {
                    // Fall back to raw bytes (may be JPEG or DCT encoded)
                    var raw = pdfImage.RawBytes;
                    if (raw.Count > 0)
                        rawBytes = raw.ToArray();
                }

                if (rawBytes is null || rawBytes.Length == 0) continue;

                var dir      = Path.GetDirectoryName(pdfPath)!;
                var baseName = Path.GetFileNameWithoutExtension(pdfPath);
                var outPath  = Path.Combine(dir, $"{baseName}_p{pageIndex}.jpg");

                try
                {
                    using var imgSharp = SixLabors.ImageSharp.Image.Load(rawBytes);
                    imgSharp.Save(outPath, new JpegEncoder { Quality = 85 });
                    return outPath;
                }
                catch
                {
                    // If ImageSharp can't decode, save raw bytes directly (may already be JPEG)
                    try
                    {
                        File.WriteAllBytes(outPath, rawBytes);
                        return outPath;
                    }
                    catch { continue; }
                }
            }
        }
        catch
        {
            // Image extraction is best-effort — never crash the pipeline
        }

        return null;
    }
}
