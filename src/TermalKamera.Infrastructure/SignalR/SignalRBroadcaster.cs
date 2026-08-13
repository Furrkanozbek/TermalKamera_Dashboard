using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;
using TermalKamera.Application.DTOs;
using TermalKamera.Application.Interfaces;
using TermalKamera.Domain.Entities;

namespace TermalKamera.Infrastructure.SignalR;

/// <summary>
/// Used by the Worker to push events to the API's SignalR hub.
/// The Worker connects as a SignalR CLIENT to the API hub.
/// </summary>
public class SignalRBroadcaster : IRealtimeBroadcaster, IAsyncDisposable
{
    private readonly HubConnection _connection;
    private readonly ILogger<SignalRBroadcaster> _logger;

    public SignalRBroadcaster(string hubUrl, ILogger<SignalRBroadcaster> logger)
    {
        _logger = logger;
        _connection = new HubConnectionBuilder()
            .WithUrl(hubUrl)
            .WithAutomaticReconnect()
            .Build();
    }

    public async Task EnsureConnectedAsync(CancellationToken ct = default)
    {
        if (_connection.State == HubConnectionState.Disconnected)
        {
            await _connection.StartAsync(ct);
            _logger.LogInformation("SignalR broadcaster connected to hub.");
        }
    }

    public async Task BroadcastNewRecordAsync(ThermalRecord record, CancellationToken ct = default)
    {
        await EnsureConnectedAsync(ct);
        await _connection.InvokeAsync("BroadcastNewRecord", MapToDto(record), ct);
    }

    public async Task BroadcastHighlightsUpdatedAsync(IEnumerable<ThermalRecord> highlights, CancellationToken ct = default)
    {
        await EnsureConnectedAsync(ct);
        var dtos = highlights.Select(MapToDto).ToList();
        await _connection.InvokeAsync("BroadcastHighlightsUpdated", dtos, ct);
    }

    public async Task BroadcastHierarchyChangedAsync(CancellationToken ct = default)
    {
        await EnsureConnectedAsync(ct);
        await _connection.InvokeAsync("BroadcastHierarchyChanged", ct);
    }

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

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
    }
}
