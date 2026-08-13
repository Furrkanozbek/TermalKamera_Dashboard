namespace TermalKamera.Application.Interfaces;

public interface IFolderManager
{
    /// <summary>Creates multiple machine folders under root.</summary>
    Task<List<string>> CreateMachinesAsync(IEnumerable<string> machineNames, CancellationToken ct = default);

    /// <summary>Creates multiple equipment folders under a machine.</summary>
    Task<List<string>> CreateEquipmentsAsync(string machine, IEnumerable<string> equipmentNames, CancellationToken ct = default);

    /// <summary>Creates multiple zone folders under a machine/equipment pair.</summary>
    Task<List<string>> CreateZonesAsync(string machine, string equipment, IEnumerable<string> zoneNames, CancellationToken ct = default);

    /// <summary>Reads the existing folder tree and returns hierarchical node data.</summary>
    List<HierarchyNode> GetHierarchy();

    /// <summary>Renames a folder (moves it). Returns the new absolute path.</summary>
    Task<string> RenameAsync(string oldAbsolutePath, string newName, CancellationToken ct = default);

    /// <summary>Deletes a folder recursively (PDFs, images, sub-folders).</summary>
    Task DeleteFolderAsync(string absolutePath, CancellationToken ct = default);
}

public record HierarchyNode(string Name, string Path, List<HierarchyNode> Children);
