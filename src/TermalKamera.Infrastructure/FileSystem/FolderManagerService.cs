using TermalKamera.Application.Interfaces;

namespace TermalKamera.Infrastructure.FileSystem;

public class FolderManagerService : IFolderManager
{
    private readonly string _rootPath;

    public FolderManagerService(string rootPath) => _rootPath = rootPath;

    // ── Create ───────────────────────────────────────────────────────────────

    public Task<List<string>> CreateMachinesAsync(IEnumerable<string> machineNames, CancellationToken ct = default)
    {
        var created = new List<string>();
        foreach (var name in machineNames)
        {
            if (string.IsNullOrWhiteSpace(name)) continue;
            var dir = Path.Combine(_rootPath, Sanitize(name));
            if (EnsureCreated(dir)) created.Add(dir);
        }
        return Task.FromResult(created);
    }

    public Task<List<string>> CreateEquipmentsAsync(string machine, IEnumerable<string> equipmentNames, CancellationToken ct = default)
    {
        var created = new List<string>();
        var machineDir = Path.Combine(_rootPath, Sanitize(machine));
        foreach (var name in equipmentNames)
        {
            if (string.IsNullOrWhiteSpace(name)) continue;
            var dir = Path.Combine(machineDir, Sanitize(name));
            if (EnsureCreated(dir)) created.Add(dir);
        }
        return Task.FromResult(created);
    }

    public Task<List<string>> CreateZonesAsync(string machine, string equipment, IEnumerable<string> zoneNames, CancellationToken ct = default)
    {
        var created = new List<string>();
        var equipDir = Path.Combine(_rootPath, Sanitize(machine), Sanitize(equipment));
        foreach (var name in zoneNames)
        {
            if (string.IsNullOrWhiteSpace(name)) continue;
            var dir = Path.Combine(equipDir, Sanitize(name));
            if (EnsureCreated(dir)) created.Add(dir);
        }
        return Task.FromResult(created);
    }

    // ── Rename ───────────────────────────────────────────────────────────────

    public Task<string> RenameAsync(string oldAbsolutePath, string newName, CancellationToken ct = default)
    {
        if (!Directory.Exists(oldAbsolutePath))
            throw new DirectoryNotFoundException($"Klasör bulunamadı: {oldAbsolutePath}");

        var parent  = Path.GetDirectoryName(oldAbsolutePath)
                      ?? throw new InvalidOperationException("Parent directory is null.");
        var newPath = Path.Combine(parent, Sanitize(newName));

        if (string.Equals(oldAbsolutePath, newPath, StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(newPath); // no-op

        if (Directory.Exists(newPath))
            throw new IOException($"Bu isimde bir klasör zaten var: {newName}");

        Directory.Move(oldAbsolutePath, newPath);
        return Task.FromResult(newPath);
    }

    // ── Delete ───────────────────────────────────────────────────────────────

    public Task DeleteFolderAsync(string absolutePath, CancellationToken ct = default)
    {
        // Safety guard: path must be inside our root
        var fullRoot = Path.GetFullPath(_rootPath);
        var fullPath = Path.GetFullPath(absolutePath);
        if (!fullPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Silme işlemi yalnızca proje kök dizini altındaki klasörler için geçerlidir.");

        if (Directory.Exists(absolutePath))
            Directory.Delete(absolutePath, recursive: true);

        return Task.CompletedTask;
    }

    // ── Hierarchy tree ───────────────────────────────────────────────────────

    public List<HierarchyNode> GetHierarchy()
    {
        if (!Directory.Exists(_rootPath)) return [];

        return Directory
            .GetDirectories(_rootPath)
            .Select(machineDir => BuildNode(machineDir, depth: 0))
            .OrderBy(n => n.Name)
            .ToList();
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    private static HierarchyNode BuildNode(string dir, int depth)
    {
        var name = Path.GetFileName(dir);
        var children = depth < 2
            ? Directory.GetDirectories(dir)
                       .Select(d => BuildNode(d, depth + 1))
                       .OrderBy(n => n.Name)
                       .ToList()
            : new List<HierarchyNode>();

        return new HierarchyNode(name, dir, children);
    }

    private static bool EnsureCreated(string path)
    {
        if (Directory.Exists(path)) return false;
        Directory.CreateDirectory(path);
        return true;
    }

    private static string Sanitize(string name)
        => string.Join("_", name.Split(Path.GetInvalidFileNameChars())).Trim();
}
