using TermalKamera.Application.DTOs;
using TermalKamera.Application.Interfaces;
using TermalKamera.Domain.Entities;

namespace TermalKamera.Application.UseCases;

public class ProcessPdfUseCase
{
    private readonly IPdfProcessor _pdfProcessor;
    private readonly IThermalRecordRepository _repository;
    private readonly IRealtimeBroadcaster _broadcaster;

    public ProcessPdfUseCase(
        IPdfProcessor pdfProcessor,
        IThermalRecordRepository repository,
        IRealtimeBroadcaster broadcaster)
    {
        _pdfProcessor = pdfProcessor;
        _repository = repository;
        _broadcaster = broadcaster;
    }

    public async Task ExecuteAsync(string pdfPath, string machine, string equipment, string zone, CancellationToken ct = default)
    {
        var hash = ComputeHash(pdfPath);
        var pages = await _pdfProcessor.ProcessAsync(pdfPath, machine, equipment, zone, ct);

        foreach (var page in pages)
        {
            // Skip pages already in DB (idempotent)
            if (await _repository.ExistsAsync(hash, page.PageIndex, ct))
                continue;

            // Compute DisplayName: "27.07.2026 - N"
            var datePart = page.CapturedAt.ToString("dd.MM.yyyy");
            var existingCount = await _repository.CountSameDayAsync(machine, equipment, zone, page.CapturedAt.Date, ct);
            var displayName = $"{datePart} - {existingCount + 1}";

            var record = new ThermalRecord
            {
                Machine            = machine,
                Equipment          = equipment,
                Zone               = zone,
                MaxTemp            = page.MaxTemp,
                MinTemp            = page.MinTemp,
                CapturedAt         = page.CapturedAt,
                ProcessedAt        = DateTime.UtcNow,
                DisplayName        = displayName,
                SourcePdfPath      = pdfPath,
                SourcePdfPathHash  = hash,
                PageIndex          = page.PageIndex,
                ImagePath          = page.SavedImagePath ?? string.Empty
            };

            await _repository.AddAsync(record, ct);
            await _repository.SaveChangesAsync(ct);

            // Broadcast real-time
            await _broadcaster.BroadcastNewRecordAsync(record, ct);

            // If severity warrants, push updated highlights
            if (record.Severity != Domain.Enums.AlertSeverity.Normal)
            {
                var highlights = await _repository.GetHighlightsAsync(ct: ct);
                await _broadcaster.BroadcastHighlightsUpdatedAsync(highlights, ct);
            }
        }
    }

    private static string ComputeHash(string path)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(path);
        return Convert.ToHexString(sha.ComputeHash(bytes));
    }
}
