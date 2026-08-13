using TermalKamera.Application.Interfaces;

namespace TermalKamera.Application.UseCases;

public class DeleteRecordUseCase
{
    private readonly IThermalRecordRepository _repository;
    private readonly IRealtimeBroadcaster _broadcaster;

    public DeleteRecordUseCase(IThermalRecordRepository repository, IRealtimeBroadcaster broadcaster)
    {
        _repository  = repository;
        _broadcaster = broadcaster;
    }

    /// <summary>
    /// Deletes a single ThermalRecord from DB and removes its associated
    /// image and source PDF from disk.
    /// </summary>
    public async Task ExecuteAsync(int id, CancellationToken ct = default)
    {
        var record = await _repository.GetByIdAsync(id, ct)
                     ?? throw new KeyNotFoundException($"Kayıt bulunamadı: {id}");

        // 1. Remove physical files
        TryDelete(record.ImagePath);
        TryDelete(record.SourcePdfPath);

        // 2. Remove from DB
        await _repository.DeleteAsync(id, ct);
        await _repository.SaveChangesAsync(ct);

        // 3. Refresh highlights (a high-severity record may have been removed)
        var highlights = await _repository.GetHighlightsAsync(ct: ct);
        await _broadcaster.BroadcastHighlightsUpdatedAsync(highlights, ct);
    }

    private static void TryDelete(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        try { if (File.Exists(path)) File.Delete(path); }
        catch { /* best-effort */ }
    }
}
