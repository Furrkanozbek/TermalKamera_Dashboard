using TermalKamera.Application.UseCases;
using TermalKamera.Infrastructure.FileSystem;

namespace TermalKamera.Worker;

public class ThermalWorker : BackgroundService
{
    private readonly string _rootPath;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ThermalWorker> _logger;
    private FileWatcherService? _watcher;

    public ThermalWorker(string rootPath, IServiceScopeFactory scopeFactory, ILogger<ThermalWorker> logger)
    {
        _rootPath    = rootPath;
        _scopeFactory = scopeFactory;
        _logger      = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ThermalWorker starting. Root: {Root}", _rootPath);

        // Phase 1: Bootstrap — scan all existing PDFs
        _logger.LogInformation("Starting initial scan...");
        await RunInitialScanAsync(stoppingToken);
        _logger.LogInformation("Initial scan complete.");

        // Phase 2: Start watching for new files
        using var scope = _scopeFactory.CreateScope();
        var processPdf = scope.ServiceProvider.GetRequiredService<ProcessPdfUseCase>();

        _watcher = new FileWatcherService(
            _rootPath,
            processPdf,
            scope.ServiceProvider.GetRequiredService<ILogger<FileWatcherService>>());

        _watcher.Start();
        _logger.LogInformation("FileWatcher active.");

        // Keep running until cancellation
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task RunInitialScanAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<InitialScanUseCase>();
        try
        {
            await useCase.ExecuteAsync(_rootPath, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Initial scan encountered an error.");
        }
    }

    public override void Dispose()
    {
        _watcher?.Dispose();
        base.Dispose();
    }
}
