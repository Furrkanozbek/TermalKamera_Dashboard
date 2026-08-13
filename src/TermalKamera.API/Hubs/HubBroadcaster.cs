using Microsoft.AspNetCore.SignalR;
using TermalKamera.Application.DTOs;
using TermalKamera.Application.Interfaces;
using TermalKamera.Domain.Entities;

namespace TermalKamera.API.Hubs;

/// <summary>
/// In-process implementation of IRealtimeBroadcaster for the API project.
/// Uses IHubContext to push directly to connected SignalR clients without
/// the round-trip that the Worker's SignalRBroadcaster (client-to-hub) does.
/// </summary>
public class HubBroadcaster : IRealtimeBroadcaster
{
    private readonly IHubContext<ThermalHub> _hub;

    public HubBroadcaster(IHubContext<ThermalHub> hub) => _hub = hub;

    public Task BroadcastNewRecordAsync(ThermalRecord record, CancellationToken ct = default)
        => _hub.Clients.All.SendAsync("NewRecord", MapToDto(record), ct);

    public Task BroadcastHighlightsUpdatedAsync(IEnumerable<ThermalRecord> highlights, CancellationToken ct = default)
        => _hub.Clients.All.SendAsync("HighlightsUpdated", highlights.Select(MapToDto).ToList(), ct);

    public Task BroadcastHierarchyChangedAsync(CancellationToken ct = default)
        => _hub.Clients.All.SendAsync("HierarchyChanged", ct);

    private static ThermalRecordDto MapToDto(ThermalRecord r) => new()
    {
        Id          = r.Id,
        Machine     = r.Machine,
        Equipment   = r.Equipment,
        Zone        = r.Zone,
        MaxTemp     = r.MaxTemp,
        MinTemp     = r.MinTemp,
        CapturedAt  = r.CapturedAt,
        ProcessedAt = r.ProcessedAt,
        DisplayName = r.DisplayName,
        ImagePath   = r.ImagePath,
        Severity    = r.Severity
    };
}
