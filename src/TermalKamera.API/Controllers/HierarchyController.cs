using Microsoft.AspNetCore.Mvc;
using TermalKamera.Application.DTOs;
using TermalKamera.Application.Interfaces;
using TermalKamera.Application.UseCases;

namespace TermalKamera.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HierarchyController : ControllerBase
{
    private readonly IFolderManager _folderManager;
    private readonly CreateHierarchyUseCase _createHierarchy;
    private readonly RenameHierarchyUseCase _renameHierarchy;
    private readonly DeleteHierarchyUseCase _deleteHierarchy;

    public HierarchyController(
        IFolderManager folderManager,
        CreateHierarchyUseCase createHierarchy,
        RenameHierarchyUseCase renameHierarchy,
        DeleteHierarchyUseCase deleteHierarchy)
    {
        _folderManager   = folderManager;
        _createHierarchy = createHierarchy;
        _renameHierarchy = renameHierarchy;
        _deleteHierarchy = deleteHierarchy;
    }

    /// <summary>GET /api/hierarchy — returns the current folder tree</summary>
    [HttpGet]
    public IActionResult GetHierarchy()
    {
        var nodes = _folderManager.GetHierarchy();
        return Ok(nodes);
    }

    /// <summary>POST /api/hierarchy — creates new folders (bulk)</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateHierarchyRequest request, CancellationToken ct)
    {
        try
        {
            var created = await _createHierarchy.ExecuteAsync(request, ct);
            return Ok(new { Created = created });
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    /// <summary>PUT /api/hierarchy/rename — renames a folder and updates DB</summary>
    [HttpPut("rename")]
    public async Task<IActionResult> Rename([FromBody] RenameHierarchyRequest request, CancellationToken ct)
    {
        try
        {
            await _renameHierarchy.ExecuteAsync(
                request.Level,
                request.OldAbsolutePath,
                request.NewName,
                request.Machine,
                request.Equipment,
                request.Zone,
                ct);
            return Ok();
        }
        catch (DirectoryNotFoundException ex) { return NotFound(ex.Message); }
        catch (IOException ex)               { return Conflict(ex.Message); }
        catch (Exception ex)                 { return BadRequest(ex.Message); }
    }

    /// <summary>DELETE /api/hierarchy — deletes a folder and all its records</summary>
    [HttpDelete]
    public async Task<IActionResult> Delete([FromBody] DeleteHierarchyRequest request, CancellationToken ct)
    {
        try
        {
            await _deleteHierarchy.ExecuteAsync(
                request.AbsolutePath,
                request.Machine,
                request.Equipment,
                request.Zone,
                ct);
            return Ok();
        }
        catch (UnauthorizedAccessException ex) { return Forbid(); }
        catch (Exception ex)                   { return BadRequest(ex.Message); }
    }
}

// ── Request DTOs (lightweight, controller-level only) ─────────────────────────

public class RenameHierarchyRequest
{
    public string Level           { get; set; } = "zone";
    public string OldAbsolutePath { get; set; } = string.Empty;
    public string NewName         { get; set; } = string.Empty;
    public string Machine         { get; set; } = string.Empty;
    public string? Equipment      { get; set; }
    public string? Zone           { get; set; }
}

public class DeleteHierarchyRequest
{
    public string AbsolutePath { get; set; } = string.Empty;
    public string Machine      { get; set; } = string.Empty;
    public string? Equipment   { get; set; }
    public string? Zone        { get; set; }
}
