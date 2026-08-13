using TermalKamera.Domain.Enums;

namespace TermalKamera.Application.DTOs;

public class ThermalRecordDto
{
    public int Id { get; set; }
    public string Machine { get; set; } = string.Empty;
    public string Equipment { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public double MaxTemp { get; set; }
    public double MinTemp { get; set; }
    public DateTime CapturedAt { get; set; }
    public DateTime ProcessedAt { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public AlertSeverity Severity { get; set; }
    public string SeverityLabel => Severity switch
    {
        AlertSeverity.Critical => "KRİTİK",
        AlertSeverity.Warning  => "UYARI",
        _                      => "NORMAL"
    };
}
