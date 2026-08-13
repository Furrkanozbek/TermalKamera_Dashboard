using TermalKamera.Application.Interfaces;

namespace TermalKamera.Application.UseCases;

/// <summary>
/// Runs at Worker startup: scans all existing PDFs in the root folder tree,
/// processes those not yet in the database.
/// </summary>
public class InitialScanUseCase
{
    private readonly IFolderManager _folderManager;
    private readonly ProcessPdfUseCase _processPdf;
    private readonly IThermalRecordRepository _repository;

    public InitialScanUseCase(
        IFolderManager folderManager,
        ProcessPdfUseCase processPdf,
        IThermalRecordRepository repository)
    {
        _folderManager = folderManager;
        _processPdf    = processPdf;
        _repository    = repository;
    }

    public async Task ExecuteAsync(string rootPath, CancellationToken ct = default)
    {
        if (!Directory.Exists(rootPath)) return;

        // PDFs are at depth: root\Machine\Equipment\Zone\*.pdf
        var pdfFiles = Directory.GetFiles(rootPath, "*.pdf", SearchOption.AllDirectories);

        foreach (var pdf in pdfFiles)
        {
            if (ct.IsCancellationRequested) break;

            var (machine, equipment, zone) = ParseHierarchyFromPath(rootPath, pdf);
            if (machine is null) continue;

            var hash = ComputeHash(pdf);
            // Quick check: if page 0 exists, assume the whole file was already processed
            bool alreadyProcessed = await _repository.ExistsAsync(hash, 0, ct);
            if (alreadyProcessed) continue;

            await _processPdf.ExecuteAsync(pdf, machine, equipment!, zone!, ct);
        }
    }

    private static (string? machine, string? equipment, string? zone) ParseHierarchyFromPath(string root, string pdfPath)
    {
        var rel = Path.GetRelativePath(root, Path.GetDirectoryName(pdfPath)!);
        var parts = rel.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3) return (null, null, null);
        return (parts[0], parts[1], parts[2]);
    }

    private static string ComputeHash(string path)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(path);
        return Convert.ToHexString(sha.ComputeHash(bytes));
    }
}
