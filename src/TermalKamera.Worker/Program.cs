using Microsoft.EntityFrameworkCore;
using TermalKamera.Application.Interfaces;
using TermalKamera.Application.UseCases;
using TermalKamera.Infrastructure.FileSystem;
using TermalKamera.Infrastructure.Pdf;
using TermalKamera.Infrastructure.Persistence;
using TermalKamera.Infrastructure.Repositories;
using TermalKamera.Infrastructure.SignalR;
using TermalKamera.Worker;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((ctx, services) =>
    {
        var rootPath = ctx.Configuration["ThermalCamera:RootPath"]
            ?? @"C:\Users\furka\OneDrive\TermalKamera1";

        var hubUrl = ctx.Configuration["ThermalCamera:HubUrl"]
            ?? "http://localhost:5000/hubs/thermal";

        // ── Database ──────────────────────────────────────────────────────────
        services.AddDbContext<AppDbContext>(opt =>
            opt.UseSqlite($"Data Source={Path.Combine(rootPath, "termal.db")}"));

        // ── Infrastructure ────────────────────────────────────────────────────
        services.AddScoped<IThermalRecordRepository, ThermalRecordRepository>();
        services.AddScoped<IPdfProcessor, PdfPigProcessor>();
        services.AddSingleton<IFolderManager>(_ => new FolderManagerService(rootPath));

        // ── SignalR broadcaster (singleton — long-lived connection) ───────────
        services.AddSingleton<IRealtimeBroadcaster>(sp =>
            new SignalRBroadcaster(hubUrl, sp.GetRequiredService<ILogger<SignalRBroadcaster>>()));

        // ── Use Cases ─────────────────────────────────────────────────────────
        services.AddScoped<ProcessPdfUseCase>();
        services.AddScoped<InitialScanUseCase>();

        // ── Worker ────────────────────────────────────────────────────────────
        services.AddSingleton(rootPath);
        services.AddHostedService<ThermalWorker>();
    })
    .Build();

await host.RunAsync();
