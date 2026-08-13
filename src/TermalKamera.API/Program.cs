using Microsoft.EntityFrameworkCore;
using TermalKamera.API.Hubs;
using TermalKamera.Application.Interfaces;
using TermalKamera.Application.UseCases;
using TermalKamera.Infrastructure.FileSystem;
using TermalKamera.Infrastructure.Pdf;
using TermalKamera.Infrastructure.Persistence;
using TermalKamera.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

var rootPath = builder.Configuration["ThermalCamera:RootPath"]
    ?? @"C:\Users\furka\OneDrive\TermalKamera1";

// ── Database ──────────────────────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite($"Data Source={Path.Combine(rootPath, "termal.db")}"));

// ── Domain Services ───────────────────────────────────────────────────────────
builder.Services.AddScoped<IThermalRecordRepository, ThermalRecordRepository>();
builder.Services.AddScoped<IPdfProcessor, PdfPigProcessor>();
builder.Services.AddSingleton<IFolderManager>(_ => new FolderManagerService(rootPath));
builder.Services.AddScoped<IRealtimeBroadcaster, HubBroadcaster>();

// ── Use Cases ─────────────────────────────────────────────────────────────────
builder.Services.AddScoped<ProcessPdfUseCase>();
builder.Services.AddScoped<CreateHierarchyUseCase>();
builder.Services.AddScoped<RenameHierarchyUseCase>();
builder.Services.AddScoped<DeleteHierarchyUseCase>();
builder.Services.AddScoped<DeleteRecordUseCase>();
builder.Services.AddScoped<GetHighlightsUseCase>();
builder.Services.AddScoped<InitialScanUseCase>();

// ── SignalR ───────────────────────────────────────────────────────────────────
builder.Services.AddSignalR();

// ── API / CORS ────────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// ── Migrate DB on startup ─────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.MapHub<ThermalHub>("/hubs/thermal");

// Fallback to index.html for SPA routing
app.MapFallbackToFile("index.html");

app.Run();
