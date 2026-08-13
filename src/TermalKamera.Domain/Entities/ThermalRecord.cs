using TermalKamera.Domain.Enums;

namespace TermalKamera.Domain.Entities;

public class ThermalRecord
{
    public int Id { get; set; }

    // Hierarchy
    public string Machine { get; set; } = string.Empty;
    public string Equipment { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;

    // Temperature data
    public double MaxTemp { get; set; }
    public double MinTemp { get; set; }

    // Timestamps
    public DateTime CapturedAt { get; set; }
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;

    // Display name: e.g. "27.07.2026 - 1", "27.07.2026 - 2"
    public string DisplayName { get; set; } = string.Empty;

    // File tracking
    public string SourcePdfPath { get; set; } = string.Empty;
    public string SourcePdfPathHash { get; set; } = string.Empty;
    public int PageIndex { get; set; } = 0;  // Which page within the PDF

    // Image stored on disk, not in DB
    public string ImagePath { get; set; } = string.Empty;

    // Computed severity
    public AlertSeverity Severity => MaxTemp switch
    {
        > 160 => AlertSeverity.Critical,
        > 120 => AlertSeverity.Warning,
        _     => AlertSeverity.Normal
    };
}
