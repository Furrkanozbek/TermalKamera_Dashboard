using Microsoft.AspNetCore.SignalR;
using TermalKamera.Application.DTOs;

namespace TermalKamera.API.Hubs;

public class ThermalHub : Hub
{
    // Called by the Worker's SignalRBroadcaster client
    public async Task BroadcastNewRecord(ThermalRecordDto dto)
        => await Clients.Others.SendAsync("NewRecord", dto);

    public async Task BroadcastHighlightsUpdated(List<ThermalRecordDto> highlights)
        => await Clients.Others.SendAsync("HighlightsUpdated", highlights);

    public async Task BroadcastHierarchyChanged()
        => await Clients.Others.SendAsync("HierarchyChanged");
}
