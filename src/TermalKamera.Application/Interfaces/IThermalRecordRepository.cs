using TermalKamera.Domain.Entities;

namespace TermalKamera.Application.Interfaces;

public interface IThermalRecordRepository
{
    // ── Queries ───────────────────────────────────────────────────────────────
    Task<bool>   ExistsAsync(string pdfPathHash, int pageIndex, CancellationToken ct = default);
    Task<int>    CountSameDayAsync(string machine, string equipment, string zone, DateTime date, CancellationToken ct = default);
    Task<List<ThermalRecord>> GetHighlightsAsync(int topN = 20, CancellationToken ct = default);
    Task<List<ThermalRecord>> GetByZoneAsync(string machine, string equipment, string zone, DateTime? date = null, CancellationToken ct = default);
    Task<ThermalRecord?> GetByIdAsync(int id, CancellationToken ct = default);

    // ── Mutations ─────────────────────────────────────────────────────────────
    Task AddAsync(ThermalRecord record, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);

    /// <summary>Delete all records belonging to a hierarchy path (machine, equipment, zone are matched as prefix).</summary>
    Task DeleteByHierarchyAsync(string machine, string? equipment = null, string? zone = null, CancellationToken ct = default);

    /// <summary>Rename machine references across all records.</summary>
    Task UpdateMachineNameAsync(string oldName, string newName, CancellationToken ct = default);

    /// <summary>Rename equipment references under a specific machine.</summary>
    Task UpdateEquipmentNameAsync(string machine, string oldName, string newName, CancellationToken ct = default);

    /// <summary>Rename zone references under a specific machine+equipment.</summary>
    Task UpdateZoneNameAsync(string machine, string equipment, string oldName, string newName, CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);
}
