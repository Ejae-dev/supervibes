using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using SuperVibes4D.Helpers;
using SuperVibes4D.UI;

namespace SuperVibes4D.Commands;

/// <summary>
/// Feature 3a — Opens the Sequence Manager dialog and, on confirmation, writes
/// the <c>4D_Sequence_Code</c> parameter to all matching elements in the model.
///
/// The code format is: {LevelCode}_{DisciplineNum}_{SequenceNum}_{ItemName}
/// Example: "L01_01_03_Structural Framing"
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class AssignSequenceCodesCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var doc = commandData.Application.ActiveUIDocument.Document;

        // ── Collect levels sorted by elevation ───────────────────────────
        var levels = new FilteredElementCollector(doc)
            .OfClass(typeof(Level))
            .Cast<Level>()
            .OrderBy(l => l.Elevation)
            .ToList();

        if (levels.Count == 0)
        {
            TaskDialog.Show("SuperVibes 4D", "No levels found in the model.");
            return Result.Cancelled;
        }

        // ── Show dialog ───────────────────────────────────────────────────
        var dialog = new SequenceManagerWindow(levels, SequenceHelper.DefaultGroups.ToList());
        if (dialog.ShowDialog() != true) return Result.Cancelled;

        var activeGroups = dialog.ActiveGroups; // user may have reordered / toggled items

        // ── Ensure shared parameters exist ───────────────────────────────
        using var paramTx = new Transaction(doc, "4D: Create Sequence Parameters");
        paramTx.Start();
        try
        {
            SharedParameterHelper.EnsureParametersExist(doc);
            paramTx.Commit();
        }
        catch (Exception ex)
        {
            paramTx.RollBack();
            TaskDialog.Show("SuperVibes 4D – Error", $"Could not create parameters:\n{ex.Message}");
            return Result.Failed;
        }

        // ── Assign codes ──────────────────────────────────────────────────
        int assigned = 0;
        int unmatched = 0;

        // Collect all non-type elements with a category
        var candidateCategories = activeGroups
            .SelectMany(g => g.Categories)
            .Distinct()
            .ToList();

        using var tx = new Transaction(doc, "4D: Assign Sequence Codes");
        tx.Start();

        foreach (var bic in candidateCategories)
        {
            IList<Element> elems;
            try
            {
                elems = new FilteredElementCollector(doc)
                    .OfCategory(bic)
                    .WhereElementIsNotElementType()
                    .ToElements();
            }
            catch { continue; }

            foreach (var elem in elems)
            {
                string? levelCode = SequenceHelper.GetElementLevelCode(doc, elem);
                if (levelCode == null) { unmatched++; continue; }

                var group = SequenceHelper.MatchGroup(elem, activeGroups);
                if (group == null) { unmatched++; continue; }

                string code = SequenceHelper.BuildCode(levelCode, group);
                SharedParameterHelper.SetCode(elem, code);
                assigned++;
            }
        }

        tx.Commit();

        TaskDialog.Show("SuperVibes 4D — Sequence Codes",
            $"Assigned 4D_Sequence_Code to {assigned} element(s).\n" +
            $"{unmatched} element(s) could not be matched (no level or no matching group).\n\n" +
            "Run 'Number Sequence' next to populate 4D_Sequence_Number.");

        return Result.Succeeded;
    }
}
