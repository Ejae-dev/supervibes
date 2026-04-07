using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using SuperVibes4D.Helpers;
using SuperVibes4D.UI;
using System.Collections.Generic;
using System.Linq;

namespace SuperVibes4D.Commands;

/// <summary>
/// Feature 3b — Assigns integer sequence numbers to elements that already have
/// a 4D_Sequence_Code, ordered by true construction sequence:
///   Structure leads, then Envelope (+N floors), then Architectural (+M floors),
///   then MEP (+P floors).
///
/// The user configures the floor-lead offsets via a dialog before numbers are written.
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class NumberSequenceCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var doc = commandData.Application.ActiveUIDocument.Document;

        var allElems = new FilteredElementCollector(doc)
            .WhereElementIsNotElementType()
            .ToElements()
            .Where(e => !string.IsNullOrWhiteSpace(SharedParameterHelper.GetCode(e)))
            .ToList();

        if (allElems.Count == 0)
        {
            TaskDialog.Show("SuperVibes 4D",
                "No elements have a 4D_Sequence_Code assigned.\n" +
                "Run 'Assign Sequence Codes' first.");
            return Result.Cancelled;
        }

        // Show options dialog for construction-wave offsets
        var dlg = new NumberSequenceOptionsWindow();
        if (dlg.ShowDialog() != true) return Result.Cancelled;

        // Build level-code → elevation-order index lookup
        var levelIndex = new FilteredElementCollector(doc)
            .OfClass(typeof(Level))
            .Cast<Level>()
            .OrderBy(l => l.Elevation)
            .Select((lv, idx) => (Code: LevelNamingHelper.GetViewName(lv.Name), Index: idx))
            .ToDictionary(x => x.Code, x => x.Index, StringComparer.OrdinalIgnoreCase);

        // Cumulative phase offsets
        int envOffset  = dlg.EnvelopeLead;
        int archOffset = dlg.EnvelopeLead + dlg.ArchitecturalLead;
        int mepOffset  = dlg.EnvelopeLead + dlg.ArchitecturalLead + dlg.MepLead;

        int GetPhaseOffset(string discCode) => discCode switch
        {
            "01" => 0,
            "02" => envOffset,
            "03" => archOffset,
            _    => mepOffset,
        };

        // Group elements by code, then sort by construction time:
        //   sortKey = levelIndex * 100 + phaseOffset
        //   ties broken by phaseOffset (lower discipline = earlier), then code alphabetically
        var groups = allElems
            .GroupBy(e => SharedParameterHelper.GetCode(e)!)
            .Select(g =>
            {
                string code     = g.Key;
                var parts       = code.Split('_', 4);
                string lvlCode  = parts.Length > 0 ? parts[0] : "";
                string discCode = parts.Length > 1 ? parts[1] : "99";
                int lvlIdx      = levelIndex.TryGetValue(lvlCode, out int li) ? li : 9999;
                int phase       = GetPhaseOffset(discCode);
                int sortKey     = lvlIdx * 100 + phase;
                return (SortKey: sortKey, Phase: phase, Code: code, Elems: g.ToList());
            })
            .OrderBy(x => x.SortKey)
            .ThenBy(x => x.Phase)
            .ThenBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
            .ToList();

        using var tx = new Transaction(doc, "4D: Number Sequence");
        tx.Start();

        int counter = 1;
        foreach (var (_, _, _, elems) in groups)
        {
            foreach (var elem in elems)
                SharedParameterHelper.SetNumber(elem, counter);
            counter++;
        }

        tx.Commit();

        TaskDialog.Show("SuperVibes 4D — Number Sequence",
            $"Numbered {groups.Count} unique sequence group(s) across {allElems.Count} element(s).\n" +
            $"Sequence numbers 1–{groups.Count} written to 4D_Sequence_Number.\n\n" +
            $"Construction wave offsets applied:\n" +
            $"  Structure → Envelope:      {dlg.EnvelopeLead} floor(s) lead\n" +
            $"  Envelope → Architectural:  {dlg.ArchitecturalLead} floor(s) lead\n" +
            $"  Architectural → MEP:       {dlg.MepLead} floor(s) lead");

        return Result.Succeeded;
    }
}
