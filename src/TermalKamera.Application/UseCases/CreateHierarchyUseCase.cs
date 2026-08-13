using TermalKamera.Application.DTOs;
using TermalKamera.Application.Interfaces;

namespace TermalKamera.Application.UseCases;

public class CreateHierarchyUseCase
{
    private readonly IFolderManager _folderManager;
    private readonly IRealtimeBroadcaster _broadcaster;

    public CreateHierarchyUseCase(IFolderManager folderManager, IRealtimeBroadcaster broadcaster)
    {
        _folderManager = folderManager;
        _broadcaster   = broadcaster;
    }

    public async Task<List<string>> ExecuteAsync(CreateHierarchyRequest request, CancellationToken ct = default)
    {
        List<string> created;

        switch (request.Level.ToLowerInvariant())
        {
            case "machine":
                if (request.NewMachines.Count == 0)
                    throw new ArgumentException("En az bir makine adı girilmelidir.");
                created = await _folderManager.CreateMachinesAsync(request.NewMachines, ct);
                break;

            case "equipment":
                if (string.IsNullOrWhiteSpace(request.ExistingMachine))
                    throw new ArgumentException("Ekipman eklemek için bir makine seçilmelidir.");
                if (request.NewEquipments.Count == 0)
                    throw new ArgumentException("En az bir ekipman adı girilmelidir.");
                created = await _folderManager.CreateEquipmentsAsync(request.ExistingMachine, request.NewEquipments, ct);
                break;

            case "zone":
            default:
                if (string.IsNullOrWhiteSpace(request.ExistingMachine))
                    throw new ArgumentException("Bölge eklemek için bir makine seçilmelidir.");
                if (string.IsNullOrWhiteSpace(request.ExistingEquipment))
                    throw new ArgumentException("Bölge eklemek için bir ekipman seçilmelidir.");
                if (request.Zones.Count == 0)
                    throw new ArgumentException("En az bir bölge adı girilmelidir.");
                created = await _folderManager.CreateZonesAsync(request.ExistingMachine, request.ExistingEquipment, request.Zones, ct);
                break;
        }

        if (created.Any())
            await _broadcaster.BroadcastHierarchyChangedAsync(ct);

        return created;
    }
}
