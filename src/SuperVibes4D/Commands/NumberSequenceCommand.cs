using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using SuperVibes4D.Helpers;

namespace SuperVibes4D.Commands;

/// <summary>
/// Feature 3b — Reads <c>4D_Sequence_Code</c> from all elements and writes
/// a simple integer counter into <c>4D_Sequence_Number</c>.
///
/// Elements are grouped by their code value and sorted alphabetically,
/// which — given the L##_DD_SS_ prefix format — naturally aligns with
/// construction order.  All elements sharing the same code receive the
/// same sequence number.
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class NumberSequenceCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var doc = commandData.Application.ActiveUIDocument.Document;

        // Collect all elements that have a non-empty 4D_Sequence_Code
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

        // Group by code → sort alphabetically → assign integer counter
        var groups = allElems
            .GroupBy(e => SharedParameterHelper.GetCode(e)!)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        using var tx = new Transaction(doc, "4D: Number Sequence");
        tx.Start();

        int counter = 1;
        foreach (var group in groups)
        {
            foreach (var elem in group)
                SharedParameterHelper.SetNumber(elem, counter);
            counter++;
        }

        tx.Commit();

        TaskDialog.Show("SuperVibes 4D — Number Sequence",
            $"Numbered {groups.Count} unique sequence group(s) across {allElems.Count} element(s).\n" +
            $"Sequence numbers 1–{groups.Count} have been written to 4D_Sequence_Number.");

        return Result.Succeeded;
    }
}
