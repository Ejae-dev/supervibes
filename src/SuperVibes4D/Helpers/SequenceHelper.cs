using Autodesk.Revit.DB;

namespace SuperVibes4D.Helpers;

/// <summary>
/// Defines the typical construction-sequence groups used by the Sequence Manager.
///
/// Code format: {LevelCode}_{DisciplineNum:D2}_{SequenceNum:D2}_{ItemName}
///   e.g. "L01_01_01_Floors"
///
/// Discipline codes
///   01 Structural
///   02 Architectural
///   03 Fire Protection
///   04 Plumbing
///   05 HVAC
///   06 Electrical
/// </summary>
public static class SequenceHelper
{
    public record SequenceGroup(
        string DisciplineCode,   // "01"–"06"
        string DisciplineName,   // "Structural"
        string SequenceCode,     // "01"
        string ItemName,         // "Floors"
        BuiltInCategory[] Categories,
        bool StructuralOnly = false);   // true = only structural-flagged instances

    public static readonly IReadOnlyList<SequenceGroup> DefaultGroups =
    [
        // ── Structural (01) ──────────────────────────────────────────────
        new("01", "Structural", "01", "Floors",
            [BuiltInCategory.OST_Floors], StructuralOnly: true),

        new("01", "Structural", "02", "Structural Columns",
            [BuiltInCategory.OST_StructuralColumns]),

        new("01", "Structural", "03", "Structural Framing",
            [BuiltInCategory.OST_StructuralFraming]),

        new("01", "Structural", "04", "Foundations",
            [BuiltInCategory.OST_StructuralFoundation]),

        // ── Architectural (02) ───────────────────────────────────────────
        new("02", "Architectural", "01", "Floors",
            [BuiltInCategory.OST_Floors], StructuralOnly: false),

        new("02", "Architectural", "02", "Exterior Walls",
            [BuiltInCategory.OST_Walls]),

        new("02", "Architectural", "03", "Interior Walls",
            [BuiltInCategory.OST_Walls]),

        new("02", "Architectural", "04", "Curtain Walls",
            [BuiltInCategory.OST_CurtainWallPanels, BuiltInCategory.OST_CurtainWallMullions]),

        new("02", "Architectural", "05", "Doors",
            [BuiltInCategory.OST_Doors]),

        new("02", "Architectural", "06", "Windows",
            [BuiltInCategory.OST_Windows]),

        new("02", "Architectural", "07", "Ceilings",
            [BuiltInCategory.OST_Ceilings]),

        new("02", "Architectural", "08", "Stairs",
            [BuiltInCategory.OST_Stairs]),

        new("02", "Architectural", "09", "Roofs",
            [BuiltInCategory.OST_Roofs]),

        // ── Fire Protection (03) ─────────────────────────────────────────
        new("03", "Fire Protection", "01", "Sprinkler Mains",
            [BuiltInCategory.OST_PipeCurves]),

        new("03", "Fire Protection", "02", "Sprinkler Branches",
            [BuiltInCategory.OST_PipeFitting]),

        new("03", "Fire Protection", "03", "Sprinkler Heads",
            [BuiltInCategory.OST_Sprinklers]),

        // ── Plumbing (04) ────────────────────────────────────────────────
        new("04", "Plumbing", "01", "Sanitary Waste",
            [BuiltInCategory.OST_PipeCurves]),

        new("04", "Plumbing", "02", "Storm Drainage",
            [BuiltInCategory.OST_PipeCurves]),

        new("04", "Plumbing", "03", "Domestic Water",
            [BuiltInCategory.OST_PipeCurves]),

        // ── HVAC (05) ────────────────────────────────────────────────────
        new("05", "HVAC", "01", "Ductwork Mains",
            [BuiltInCategory.OST_DuctCurves]),

        new("05", "HVAC", "02", "Ductwork Branches",
            [BuiltInCategory.OST_DuctFitting]),

        new("05", "HVAC", "03", "HVAC Equipment",
            [BuiltInCategory.OST_MechanicalEquipment]),

        new("05", "HVAC", "04", "Diffusers and Grilles",
            [BuiltInCategory.OST_DuctTerminal]),

        // ── Electrical (06) ──────────────────────────────────────────────
        new("06", "Electrical", "01", "Conduit",
            [BuiltInCategory.OST_Conduit]),

        new("06", "Electrical", "02", "Cable Trays",
            [BuiltInCategory.OST_CableTray]),

        new("06", "Electrical", "03", "Panels and Equipment",
            [BuiltInCategory.OST_ElectricalEquipment]),

        new("06", "Electrical", "04", "Devices and Fixtures",
            [BuiltInCategory.OST_ElectricalFixtures]),
    ];

    /// <summary>
    /// Builds the full 4D_Sequence_Code string for a given level and group.
    /// </summary>
    public static string BuildCode(string levelCode, SequenceGroup group)
        => $"{levelCode}_{group.DisciplineCode}_{group.SequenceCode}_{group.ItemName}";

    /// <summary>
    /// Matches an element to a sequence group based on its Revit category
    /// and (optionally) its Structural parameter.
    /// Returns null if no group matches.
    /// </summary>
    public static SequenceGroup? MatchGroup(Element elem, IList<SequenceGroup> groups)
    {
        if (elem.Category == null) return null;
        var bic = (BuiltInCategory)elem.Category.Id.Value;

        foreach (var g in groups)
        {
            if (!g.Categories.Contains(bic)) continue;

            if (g.StructuralOnly)
            {
                var strParam = elem.get_Parameter(BuiltInParameter.FLOOR_PARAM_IS_STRUCTURAL);
                bool isStructural = strParam?.AsInteger() == 1;
                if (!isStructural) continue;
            }
            else if (g.DisciplineCode == "02" && g.SequenceCode == "01")
            {
                // Architectural floors = NOT structural
                var strParam = elem.get_Parameter(BuiltInParameter.FLOOR_PARAM_IS_STRUCTURAL);
                bool isStructural = strParam?.AsInteger() == 1;
                if (isStructural) continue;
            }

            return g;
        }

        return null;
    }

    /// <summary>
    /// Returns the level code (e.g. "L01") for the level that hosts an element.
    /// </summary>
    public static string? GetElementLevelCode(Document doc, Element elem)
    {
        ElementId? levelId = null;

        if (elem is FamilyInstance fi && fi.Host is Level)
            levelId = ((Level)fi.Host).Id;

        if (levelId == null || levelId == ElementId.InvalidElementId)
        {
            var p = elem.get_Parameter(BuiltInParameter.LEVEL_PARAM)
                 ?? elem.get_Parameter(BuiltInParameter.SCHEDULE_LEVEL_PARAM)
                 ?? elem.get_Parameter(BuiltInParameter.STAIRS_BASE_LEVEL_PARAM);
            levelId = p?.AsElementId();
        }

        if (levelId == null || levelId == ElementId.InvalidElementId) return null;

        var level = doc.GetElement(levelId) as Level;
        if (level == null) return null;

        return LevelNamingHelper.GetViewName(level.Name);
    }
}
