using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using TermalKamera.Application.UseCases;

namespace TermalKamera.Infrastructure.FileSystem;

/// <summary>
/// Watches the OneDrive root for new PDF files and processes them.
/// Uses Polly retry to handle "file in use" during OneDrive sync.
/// </summary>
public class FileWatcherService : IDisposable
{
    private readonly string _rootPath;
    private readonly ProcessPdfUseCase _processPdf;
    private readonly ILogger<FileWatcherService> _logger;
    private FileSystemWatcher? _watcher;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private readonly AsyncRetryPolicy _retryPolicy = Policy
        .Handle<IOException>()
        .WaitAndRetryAsync(
            retryCount: 5,
            sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
            onRetry: (ex, ts, attempt, _) =>
                Console.WriteLine($"[Retry {attempt}] File in use, waiting {ts.TotalSeconds:F0}s — {ex.Message}"));

    public FileWatcherService(string rootPath, ProcessPdfUseCase processPdf, ILogger<FileWatcherService> logger)
    {
        _rootPath   = rootPath;
        _processPdf = processPdf;
        _logger     = logger;
    }

    public void Start()
    {
        if (!Directory.Exists(_rootPath))
        {
            _logger.LogWarning("Root path does not exist: {Path}", _rootPath);
            return;
        }

        _watcher = new FileSystemWatcher(_rootPath)
        {
            Filter                = "*.pdf",
            IncludeSubdirectories = true,
            NotifyFilter          = NotifyFilters.FileName | NotifyFilters.LastWrite
        };

        _watcher.Created += OnFileCreated;
        _watcher.EnableRaisingEvents = true;

        _logger.LogInformation("FileWatcher started on: {Path}", _rootPath);
    }

    private void OnFileCreated(object sender, FileSystemEventArgs e)
    {
        // Fire-and-forget with Polly retry, parsing path hierarchy
        _ = HandleNewFileAsync(e.FullPath);
    }

    private async Task HandleNewFileAsync(string fullPath)
    {
        var (machine, equipment, zone) = ParseHierarchy(fullPath);
        if (machine is null)
        {
            _logger.LogWarning("Unexpected file location (not machine/equipment/zone depth): {Path}", fullPath);
            return;
        }

        await _semaphore.WaitAsync();
        try
        {
            await _retryPolicy.ExecuteAsync(async () =>
            {
                // Verify file is readable (not locked by OneDrive)
                using var fs = File.Open(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                fs.Close();
                await _processPdf.ExecuteAsync(fullPath, machine, equipment!, zone!);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process PDF after retries: {Path}", fullPath);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private (string? machine, string? equipment, string? zone) ParseHierarchy(string pdfPath)
    {
        var rel = Path.GetRelativePath(_rootPath, Path.GetDirectoryName(pdfPath)!);
        var parts = rel.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3) return (null, null, null);
        return (parts[0], parts[1], parts[2]);
    }

    public void Dispose()
    {
        _watcher?.Dispose();
        _semaphore.Dispose();
    }
}
