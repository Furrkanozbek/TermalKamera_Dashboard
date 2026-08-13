using Microsoft.EntityFrameworkCore;
using TermalKamera.Application.Interfaces;
using TermalKamera.Domain.Entities;
using TermalKamera.Domain.Enums;
using TermalKamera.Infrastructure.Persistence;

namespace TermalKamera.Infrastructure.Repositories;

public class ThermalRecordRepository : IThermalRecordRepository
{
    private readonly AppDbContext _db;

    public ThermalRecordRepository(AppDbContext db) => _db = db;

    // ── Queries ───────────────────────────────────────────────────────────────

    public Task<bool> ExistsAsync(string pdfPathHash, int pageIndex, CancellationToken ct = default)
        => _db.ThermalRecords
              .AnyAsync(r => r.SourcePdfPathHash == pdfPathHash && r.PageIndex == pageIndex, ct);

    public Task<int> CountSameDayAsync(string machine, string equipment, string zone, DateTime date, CancellationToken ct = default)
        => _db.ThermalRecords
              .CountAsync(r => r.Machine == machine
                            && r.Equipment == equipment
                            && r.Zone == zone
                            && r.CapturedAt.Date == date.Date, ct);

    public Task<List<ThermalRecord>> GetHighlightsAsync(int topN = 20, CancellationToken ct = default)
        => _db.ThermalRecords
              .Where(r => r.MaxTemp > 120)
              .OrderByDescending(r => r.MaxTemp)
              .Take(topN)
              .ToListAsync(ct);

    public Task<List<ThermalRecord>> GetByZoneAsync(
        string machine, string equipment, string zone,
        DateTime? date = null,
        CancellationToken ct = default)
    {
        var q = _db.ThermalRecords
                   .Where(r => r.Machine == machine && r.Equipment == equipment && r.Zone == zone);

        if (date.HasValue)
            q = q.Where(r => r.CapturedAt.Date == date.Value.Date);

        return q.OrderBy(r => r.CapturedAt).ToListAsync(ct);
    }

    public Task<ThermalRecord?> GetByIdAsync(int id, CancellationToken ct = default)
        => _db.ThermalRecords.FirstOrDefaultAsync(r => r.Id == id, ct);

    // ── Mutations ─────────────────────────────────────────────────────────────

    public async Task AddAsync(ThermalRecord record, CancellationToken ct = default)
        => await _db.ThermalRecords.AddAsync(record, ct);

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var record = await _db.ThermalRecords.FindAsync([id], ct);
        if (record is not null) _db.ThermalRecords.Remove(record);
    }

    public async Task DeleteByHierarchyAsync(
        string machine, string? equipment = null, string? zone = null,
        CancellationToken ct = default)
    {
        var q = _db.ThermalRecords.Where(r => r.Machine == machine);
        if (equipment is not null) q = q.Where(r => r.Equipment == equipment);
        if (zone is not null)      q = q.Where(r => r.Zone == zone);

        var records = await q.ToListAsync(ct);
        _db.ThermalRecords.RemoveRange(records);
    }

    public async Task UpdateMachineNameAsync(string oldName, string newName, CancellationToken ct = default)
    {
        var records = await _db.ThermalRecords.Where(r => r.Machine == oldName).ToListAsync(ct);
        foreach (var r in records) r.Machine = newName;
    }

    public async Task UpdateEquipmentNameAsync(string machine, string oldName, string newName, CancellationToken ct = default)
    {
        var records = await _db.ThermalRecords
                               .Where(r => r.Machine == machine && r.Equipment == oldName)
                               .ToListAsync(ct);
        foreach (var r in records) r.Equipment = newName;
    }

    public async Task UpdateZoneNameAsync(string machine, string equipment, string oldName, string newName, CancellationToken ct = default)
    {
        var records = await _db.ThermalRecords
                               .Where(r => r.Machine == machine && r.Equipment == equipment && r.Zone == oldName)
                               .ToListAsync(ct);
        foreach (var r in records) r.Zone = newName;
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}
