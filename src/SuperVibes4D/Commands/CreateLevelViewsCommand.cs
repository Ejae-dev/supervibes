using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using SuperVibes4D.Helpers;

namespace SuperVibes4D.Commands;

/// <summary>
/// Feature 1 — Creates one section-boxed 3D isometric view per level.
///
/// Naming convention
///   "Level 1"      → L01
///   "Level 10"     → L10
///   "Basement 1"   → B01
///
/// Section box Z extents
///   bottom = levelElevation  - 1 ft
///   top    = nextLevelElev   - 1 ft   (excludes next level's slab)
///   (top defaults to levelElev + 14 ft for the uppermost/only level)
///
/// If a view named "4D_Default" already exists as a template, it is applied.
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class CreateLevelViewsCommand : IExternalCommand
{
    private const double DefaultLevelHeightFt = 14.0;
    private const string DefaultTemplateName  = "4D_Default";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var doc = commandData.Application.ActiveUIDocument.Document;

        // Collect levels sorted by elevation
        var levels = new FilteredElementCollector(doc)
            .OfClass(typeof(Level))
            .Cast<Level>()
            .OrderBy(l => l.Elevation)
            .ToList();

        if (levels.Count == 0)
        {
            TaskDialog.Show("SuperVibes 4D", "No levels found in this model.");
            return Result.Cancelled;
        }

        // Get 3D view family type
        var vft = new FilteredElementCollector(doc)
            .OfClass(typeof(ViewFamilyType))
            .Cast<ViewFamilyType>()
            .FirstOrDefault(t => t.ViewFamily == ViewFamily.ThreeDimensional);

        if (vft == null)
        {
            message = "No 3D view family type found in the document.";
            return Result.Failed;
        }

        // Pre-compute XY extents once (all level views share the same footprint)
        var (xyMin, xyMax) = SectionBoxHelper.GetModelXYExtents(doc, xyPadFeet: 10.0);

        var created = new List<string>();
        var skipped = new List<string>();

        using var tx = new Transaction(doc, "4D: Create Level Section-Box Views");
        tx.Start();

        for (int i = 0; i < levels.Count; i++)
        {
            var level      = levels[i];
            var nextLevel  = i + 1 < levels.Count ? levels[i + 1] : null;

            string viewName = LevelNamingHelper.GetViewName(level.Name);

            // Skip if a view with this name already exists
            bool exists = new FilteredElementCollector(doc)
                .OfClass(typeof(View3D))
                .Cast<View3D>()
                .Any(v => !v.IsTemplate && v.Name == viewName);

            if (exists)
            {
                skipped.Add(viewName);
                continue;
            }

            double thisElev = level.Elevation;
            double nextElev = nextLevel?.Elevation ?? (thisElev + DefaultLevelHeightFt);

            // Create isometric 3D view
            var view = View3D.CreateIsometric(doc, vft.Id);
            view.Name = viewName;

            // Build and apply section box
            var bb = new BoundingBoxXYZ
            {
                Min = new XYZ(xyMin.X, xyMin.Y, thisElev - 1.0),
                Max = new XYZ(xyMax.X, xyMax.Y, nextElev - 1.0)
            };
            view.SetSectionBox(bb);
            view.IsSectionBoxActive = true;

            // Apply default template if present
            SectionBoxHelper.ApplyTemplateByName(doc, view, DefaultTemplateName);

            created.Add(viewName);
        }

        tx.Commit();

        // Report results
        var sb = new System.Text.StringBuilder();
        if (created.Count > 0)
            sb.AppendLine($"Created {created.Count} view(s): {string.Join(", ", created)}");
        if (skipped.Count > 0)
            sb.AppendLine($"Skipped {skipped.Count} already-existing view(s): {string.Join(", ", skipped)}");

        TaskDialog.Show("SuperVibes 4D — Create Level Views", sb.ToString());
        return Result.Succeeded;
    }
}
