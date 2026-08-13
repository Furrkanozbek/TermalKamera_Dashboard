using TermalKamera.Domain.Entities;

namespace TermalKamera.Application.Interfaces;

public interface IRealtimeBroadcaster
{
    Task BroadcastNewRecordAsync(ThermalRecord record, CancellationToken ct = default);
    Task BroadcastHighlightsUpdatedAsync(IEnumerable<ThermalRecord> highlights, CancellationToken ct = default);
    Task BroadcastHierarchyChangedAsync(CancellationToken ct = default);
}
