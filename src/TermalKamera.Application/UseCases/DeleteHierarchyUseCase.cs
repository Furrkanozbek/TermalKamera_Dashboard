using TermalKamera.Application.Interfaces;

namespace TermalKamera.Application.UseCases;

public class DeleteHierarchyUseCase
{
    private readonly IFolderManager _folderManager;
    private readonly IThermalRecordRepository _repository;
    private readonly IRealtimeBroadcaster _broadcaster;

    public DeleteHierarchyUseCase(IFolderManager folderManager, IThermalRecordRepository repository, IRealtimeBroadcaster broadcaster)
    {
        _folderManager = folderManager;
        _repository    = repository;
        _broadcaster   = broadcaster;
    }

    /// <summary>
    /// Deletes a hierarchy node and ALL its children — both physically and from the DB.
    /// machine / equipment / zone: determines which DB records to purge.
    /// absolutePath: the folder to delete recursively.
    /// </summary>
    public async Task ExecuteAsync(
        string absolutePath,
        string machine,
        string? equipment = null,
        string? zone = null,
        CancellationToken ct = default)
    {
        // 1. Delete physical folder (recursive)
        await _folderManager.DeleteFolderAsync(absolutePath, ct);

        // 2. Delete DB records
        await _repository.DeleteByHierarchyAsync(machine, equipment, zone, ct);
        await _repository.SaveChangesAsync(ct);

        // 3. Notify clients
        await _broadcaster.BroadcastHierarchyChangedAsync(ct);
    }
}
