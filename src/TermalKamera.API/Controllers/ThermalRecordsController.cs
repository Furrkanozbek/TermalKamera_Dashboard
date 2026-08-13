using Microsoft.AspNetCore.Mvc;
using TermalKamera.Application.DTOs;
using TermalKamera.Application.Interfaces;
using TermalKamera.Application.UseCases;
using TermalKamera.Domain.Entities;

namespace TermalKamera.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ThermalRecordsController : ControllerBase
{
    private readonly IThermalRecordRepository _repository;
    private readonly GetHighlightsUseCase _getHighlights;
    private readonly DeleteRecordUseCase _deleteRecord;
    private readonly ProcessPdfUseCase _processPdf;

    public ThermalRecordsController(
        IThermalRecordRepository repository,
        GetHighlightsUseCase getHighlights,
        DeleteRecordUseCase deleteRecord,
        ProcessPdfUseCase processPdf)
    {
        _repository   = repository;
        _getHighlights = getHighlights;
        _deleteRecord  = deleteRecord;
        _processPdf    = processPdf;
    }

    /// <summary>GET /api/thermalrecords/highlights?topN=20</summary>
    [HttpGet("highlights")]
    public async Task<IActionResult> GetHighlights([FromQuery] int topN = 20, CancellationToken ct = default)
    {
        var records = await _getHighlights.ExecuteAsync(topN, ct);
        return Ok(records.Select(MapToDto));
    }

    /// <summary>GET /api/thermalrecords?machine=X&equipment=Y&zone=Z&date=2026-08-13</summary>
    [HttpGet]
    public async Task<IActionResult> GetByZone(
        [FromQuery] string machine,
        [FromQuery] string equipment,
        [FromQuery] string zone,
        [FromQuery] string? date = null,
        CancellationToken ct = default)
    {
        DateTime? parsedDate = null;
        if (date is not null && DateTime.TryParse(date, out var d))
            parsedDate = d.Date;

        var records = await _repository.GetByZoneAsync(machine, equipment, zone, parsedDate, ct);
        return Ok(records.Select(MapToDto));
    }

    /// <summary>GET /api/thermalrecords/image?path=... — serves stored images</summary>
    [HttpGet("image")]
    public IActionResult GetImage([FromQuery] string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path))
            return NotFound();

        var bytes = System.IO.File.ReadAllBytes(path);
        return File(bytes, "image/jpeg");
    }

    /// <summary>DELETE /api/thermalrecords/{id} — deletes record + physical files</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        try
        {
            await _deleteRecord.ExecuteAsync(id, ct);
            return Ok();
        }
        catch (KeyNotFoundException ex) { return NotFound(ex.Message); }
        catch (Exception ex)            { return BadRequest(ex.Message); }
    }

    /// <summary>POST /api/thermalrecords/upload — upload PDF via browser</summary>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload(
        [FromForm] string machine,
        [FromForm] string equipment,
        [FromForm] string zone,
        IFormFileCollection files,
        CancellationToken ct)
    {
        if (files.Count == 0) return BadRequest("En az bir PDF dosyası seçin.");

        var results = new List<string>();
        foreach (var file in files)
        {
            if (file.Length == 0) continue;

            // Save to OneDrive folder (zone directory)
            var zoneDir = Path.Combine(
                HttpContext.RequestServices.GetRequiredService<IFolderManager>()
                    .GetHierarchy()
                    .FirstOrDefault(m => m.Name == machine)
                    ?.Children.FirstOrDefault(e => e.Name == equipment)
                    ?.Children.FirstOrDefault(z => z.Name == zone)
                    ?.Path
                ?? throw new InvalidOperationException($"Klasör bulunamadı: {machine}/{equipment}/{zone}"));

            // Actually use the path directly from hierarchy or reconstruct it
            var rootPath = HttpContext.RequestServices.GetRequiredService<IConfiguration>()["ThermalCamera:RootPath"]
                           ?? @"C:\Users\furka\OneDrive\TermalKamera1";
            var savePath = Path.Combine(rootPath, machine, equipment, zone, file.FileName);

            await using var stream = new FileStream(savePath, FileMode.Create);
            await file.CopyToAsync(stream, ct);

            // Process immediately
            await _processPdf.ExecuteAsync(savePath, machine, equipment, zone, ct);
            results.Add(file.FileName);
        }

        return Ok(new { Uploaded = results });
    }

    private static ThermalRecordDto MapToDto(ThermalRecord r) => new()
    {
        Id          = r.Id,
        Machine     = r.Machine,
        Equipment   = r.Equipment,
        Zone        = r.Zone,
        MaxTemp     = r.MaxTemp,
        MinTemp     = r.MinTemp,
        CapturedAt  = r.CapturedAt,
        ProcessedAt = r.ProcessedAt,
        DisplayName = r.DisplayName,
        ImagePath   = r.ImagePath,
        Severity    = r.Severity
    };
}
