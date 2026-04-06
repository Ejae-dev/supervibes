using Autodesk.Revit.DB;
using System.Collections.Generic;
using System.Linq;

namespace SuperVibes4D.Helpers;

/// <summary>
/// Defines the typical construction-sequence groups used by the Sequence Manager.
///
/// Code format: {LevelCode}_{DisciplineNum:D2}_{SequenceNum:D2}_{ItemName}
///   e.g. "L01_01_01_Floors"
///
/// Discipline codes
///   01 Structural
///   02 Envelope  (curtain wall / glazing / cladding)
///   03 Architectural
///   04 Fire Protection
///   05 Plumbing
///   06 HVAC
///   07 Electrical
/// </summary>
public static class SequenceHelper
{
    public record SequenceGroup(
        string DisciplineCode,   // "01"–"07"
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

        // ── Envelope (02) — curtain wall / glazing / cladding ────────────
        new("02", "Envelope", "01", "Curtain Wall Panels",
            [BuiltInCategory.OST_CurtainWallPanels]),

        new("02", "Envelope", "02", "Curtain Wall Mullions",
            [BuiltInCategory.OST_CurtainWallMullions]),

        new("02", "Envelope", "03", "Exterior Windows",
            [BuiltInCategory.OST_Windows]),

        // ── Architectural (03) — interior + shell ────────────────────────
        new("03", "Architectural", "01", "Floors",
            [BuiltInCategory.OST_Floors], StructuralOnly: false),

        new("03", "Architectural", "02", "Exterior Walls",
            [BuiltInCategory.OST_Walls]),

        new("03", "Architectural", "03", "Interior Walls",
            [BuiltInCategory.OST_Walls]),

        new("03", "Architectural", "04", "Roofs",
            [BuiltInCategory.OST_Roofs]),

        new("03", "Architectural", "05", "Doors",
            [BuiltInCategory.OST_Doors]),

        new("03", "Architectural", "06", "Ceilings",
            [BuiltInCategory.OST_Ceilings]),

        new("03", "Architectural", "07", "Stairs",
            [BuiltInCategory.OST_Stairs]),

        // ── Fire Protection (04) ─────────────────────────────────────────
        new("04", "Fire Protection", "01", "Sprinkler Mains",
            [BuiltInCategory.OST_PipeCurves]),

        new("04", "Fire Protection", "02", "Sprinkler Branches",
            [BuiltInCategory.OST_PipeFitting]),

        new("04", "Fire Protection", "03", "Sprinkler Heads",
            [BuiltInCategory.OST_Sprinklers]),

        // ── Plumbing (05) ────────────────────────────────────────────────
        new("05", "Plumbing", "01", "Sanitary Waste",
            [BuiltInCategory.OST_PipeCurves]),

        new("05", "Plumbing", "02", "Storm Drainage",
            [BuiltInCategory.OST_PipeCurves]),

        new("05", "Plumbing", "03", "Domestic Water",
            [BuiltInCategory.OST_PipeCurves]),

        // ── HVAC (06) ────────────────────────────────────────────────────
        new("06", "HVAC", "01", "Ductwork Mains",
            [BuiltInCategory.OST_DuctCurves]),

        new("06", "HVAC", "02", "Ductwork Branches",
            [BuiltInCategory.OST_DuctFitting]),

        new("06", "HVAC", "03", "HVAC Equipment",
            [BuiltInCategory.OST_MechanicalEquipment]),

        new("06", "HVAC", "04", "Diffusers and Grilles",
            [BuiltInCategory.OST_DuctTerminal]),

        // ── Electrical (07) ──────────────────────────────────────────────
        new("07", "Electrical", "01", "Conduit",
            [BuiltInCategory.OST_Conduit]),

        new("07", "Electrical", "02", "Cable Trays",
            [BuiltInCategory.OST_CableTray]),

        new("07", "Electrical", "03", "Panels and Equipment",
            [BuiltInCategory.OST_ElectricalEquipment]),

        new("07", "Electrical", "04", "Devices and Fixtures",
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
            else if (g.DisciplineCode == "03" && g.SequenceCode == "01")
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
    /// Returns the level code (e.g. "L01") for the level that best represents
    /// an element's physical location, using bounding-box Z as the primary
    /// method and falling back to hosted/level parameters.
    /// </summary>
    public static string? GetElementLevelCode(Document doc, Element elem)
    {
        // Primary: physical Z location — find the level whose elevation is at or
        // below the element's bounding-box bottom (+0.1 ft tolerance to avoid
        // snapping below the level due to slab/finish geometry).
        var bb = elem.get_BoundingBox(null);
        if (bb != null)
        {
            double testZ = bb.Min.Z + 0.1;
            var levels = GetLevelsSortedByElevation(doc);
            Level? matched = null;
            foreach (var lv in levels)
            {
                if (lv.Elevation <= testZ) matched = lv;
                else break;
            }
            // If below all levels (e.g. deep foundations) fall back to lowest
            matched ??= levels.Count > 0 ? levels[0] : null;
            if (matched != null)
                return LevelNamingHelper.GetViewName(matched.Name);
        }

        // Fallback: host level / level parameter
        ElementId? levelId = null;
        if (elem is FamilyInstance fi && fi.Host is Level hostLv)
            levelId = hostLv.Id;
        if (levelId == null || levelId == ElementId.InvalidElementId)
        {
            var p = elem.get_Parameter(BuiltInParameter.LEVEL_PARAM)
                 ?? elem.get_Parameter(BuiltInParameter.SCHEDULE_LEVEL_PARAM)
                 ?? elem.get_Parameter(BuiltInParameter.STAIRS_BASE_LEVEL_PARAM);
            levelId = p?.AsElementId();
        }
        if (levelId == null || levelId == ElementId.InvalidElementId) return null;
        var level = doc.GetElement(levelId) as Level;
        return level != null ? LevelNamingHelper.GetViewName(level.Name) : null;
    }

    /// <summary>Returns the floor-lead offset for this discipline used in construction ordering.</summary>
    public static int GetDefaultPhaseOffset(string disciplineCode) => disciplineCode switch
    {
        "01" => 0,   // Structural leads
        "02" => 4,   // Envelope is 4 floors behind structure
        "03" => 6,   // Architectural is 2 floors behind envelope
        _    => 8,   // MEP/Electrical after architectural
    };

    // ── Private helpers ───────────────────────────────────────────────────

    private static List<Level> GetLevelsSortedByElevation(Document doc)
        => new FilteredElementCollector(doc)
            .OfClass(typeof(Level))
            .Cast<Level>()
            .OrderBy(l => l.Elevation)
            .ToList();
}
