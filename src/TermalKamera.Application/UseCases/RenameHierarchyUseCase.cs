using TermalKamera.Application.Interfaces;

namespace TermalKamera.Application.UseCases;

public class RenameHierarchyUseCase
{
    private readonly IFolderManager _folderManager;
    private readonly IThermalRecordRepository _repository;
    private readonly IRealtimeBroadcaster _broadcaster;

    public RenameHierarchyUseCase(IFolderManager folderManager, IThermalRecordRepository repository, IRealtimeBroadcaster broadcaster)
    {
        _folderManager = folderManager;
        _repository    = repository;
        _broadcaster   = broadcaster;
    }

    /// <summary>
    /// Renames a hierarchy node (machine / equipment / zone).
    /// level: "machine" | "equipment" | "zone"
    /// oldPath: absolute filesystem path to the current folder
    /// newName: new display name
    /// machine / equipment: context needed to update DB references
    /// </summary>
    public async Task ExecuteAsync(
        string level,
        string oldAbsolutePath,
        string newName,
        string machine,
        string? equipment,
        string? zone,
        CancellationToken ct = default)
    {
        // 1. Move folder on disk
        await _folderManager.RenameAsync(oldAbsolutePath, newName, ct);

        // 2. Update DB references
        switch (level.ToLowerInvariant())
        {
            case "machine":
                await _repository.UpdateMachineNameAsync(machine, newName, ct);
                break;
            case "equipment" when equipment is not null:
                await _repository.UpdateEquipmentNameAsync(machine, equipment, newName, ct);
                break;
            case "zone" when equipment is not null && zone is not null:
                await _repository.UpdateZoneNameAsync(machine, equipment, zone, newName, ct);
                break;
        }

        await _repository.SaveChangesAsync(ct);

        // 3. Notify clients
        await _broadcaster.BroadcastHierarchyChangedAsync(ct);
    }
}
