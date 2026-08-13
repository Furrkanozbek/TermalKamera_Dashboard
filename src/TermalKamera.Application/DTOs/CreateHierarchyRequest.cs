namespace TermalKamera.Application.DTOs;

/// <summary>
/// Describes which hierarchy level to create and which items to add.
/// Level = "machine"   → NewMachines filled, rest empty
/// Level = "equipment" → ExistingMachine set, NewEquipments filled
/// Level = "zone"      → ExistingMachine + ExistingEquipment set, Zones filled
/// </summary>
public class CreateHierarchyRequest
{
    /// <summary>"machine" | "equipment" | "zone"</summary>
    public string Level { get; set; } = "zone";

    // ── Machine level ────────────────────────────────────────────────────────
    /// <summary>New machine names to create (level = machine)</summary>
    public List<string> NewMachines { get; set; } = new();

    // ── Equipment level ──────────────────────────────────────────────────────
    /// <summary>Existing machine to add equipment under</summary>
    public string? ExistingMachine { get; set; }

    /// <summary>New equipment names to create (level = equipment)</summary>
    public List<string> NewEquipments { get; set; } = new();

    // ── Zone level ───────────────────────────────────────────────────────────
    /// <summary>Existing equipment to add zones under</summary>
    public string? ExistingEquipment { get; set; }

    /// <summary>New zone names to create (level = zone)</summary>
    public List<string> Zones { get; set; } = new();
}
