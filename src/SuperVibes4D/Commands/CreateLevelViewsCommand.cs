using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using SuperVibes4D.Helpers;
using SuperVibes4D.Models;
using SuperVibes4D.UI;
using System.Collections.Generic;
using System.Linq;

namespace SuperVibes4D.Commands;

/// <summary>
/// Feature 1 — Opens a configuration dialog and creates one section-boxed
/// 3D isometric view per selected level.
///
/// Naming convention
///   "Level 1"      → L01
///   "Level 10"     → L10
///   "Basement 1"   → B01
///
/// Section box Z extents use configurable offsets (default -1.0 ft each).
/// Detail level and visual style are applied from dialog options.
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class CreateLevelViewsCommand : IExternalCommand
{
    private const double DefaultLevelHeightFt = 14.0;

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

        // Collect existing 3D view templates for the dropdown
        var templates = new FilteredElementCollector(doc)
            .OfClass(typeof(View3D))
            .Cast<View3D>()
            .Where(v => v.IsTemplate)
            .Select(v => v.Name)
            .OrderBy(n => n)
            .ToList();

        var dlg = new LevelViewOptionsWindow(levels, templates);
        if (dlg.ShowDialog() != true) return Result.Cancelled;

        var opts = dlg.Options;
        var selectedLevelIds = new HashSet<ElementId>(opts.SelectedLevelIds);
        var selectedLevels = levels.Where(l => selectedLevelIds.Contains(l.Id)).ToList();

        if (selectedLevels.Count == 0)
        {
            TaskDialog.Show("SuperVibes 4D", "No levels selected.");
            return Result.Cancelled;
        }

        // Get 3D view family type
        var vft = new FilteredElementCollector(doc)
            .OfClass(typeof(ViewFamilyType))
            .Cast<ViewFamilyType>()
            .FirstOrDefault(t => t.ViewFamily == ViewFamily.ThreeDimensional);

        if (vft == null)
        {
            message = "No 3D view family type found.";
            return Result.Failed;
        }

        // Pre-compute XY extents once (all level views share the same footprint)
        var (xyMin, xyMax) = SectionBoxHelper.GetModelXYExtents(doc, opts.XYPaddingFt);

        var created     = new List<string>();
        var skipped     = new List<string>();
        var overwritten = new List<string>();

        using var tx = new Transaction(doc, "4D: Create Level Section-Box Views");
        tx.Start();

        for (int i = 0; i < selectedLevels.Count; i++)
        {
            var level = selectedLevels[i];
            // Find next level in the full (unfiltered) list for Z top
            int fullIdx   = levels.IndexOf(level);
            var nextLevel = fullIdx + 1 < levels.Count ? levels[fullIdx + 1] : null;

            string viewName = LevelNamingHelper.GetViewName(level.Name);

            var existing = new FilteredElementCollector(doc)
                .OfClass(typeof(View3D))
                .Cast<View3D>()
                .FirstOrDefault(v => !v.IsTemplate && v.Name == viewName);

            if (existing != null)
            {
                if (!opts.OverwriteExisting) { skipped.Add(viewName); continue; }
                doc.Delete(existing.Id);
                overwritten.Add(viewName);
            }

            double thisElev = level.Elevation;
            double nextElev = nextLevel?.Elevation ?? (thisElev + DefaultLevelHeightFt);

            // Create isometric 3D view
            var view = View3D.CreateIsometric(doc, vft.Id);
            view.Name = viewName;

            // Build and apply section box using configurable offsets
            var bb = new BoundingBoxXYZ
            {
                Min       = new XYZ(xyMin.X, xyMin.Y, thisElev + opts.ZBottomOffsetFt),
                Max       = new XYZ(xyMax.X, xyMax.Y, nextElev + opts.ZTopOffsetFt),
                Transform = Transform.Identity
            };
            view.SetSectionBox(bb);
            view.IsSectionBoxActive = true;

            // Apply visual settings from options
            view.DetailLevel  = opts.DetailLevel;
            view.DisplayStyle = opts.VisualStyle;

            // Apply view template if specified
            if (!string.IsNullOrWhiteSpace(opts.ViewTemplateName))
                SectionBoxHelper.ApplyTemplateByName(doc, view, opts.ViewTemplateName);

            created.Add(viewName);
        }

        tx.Commit();

        // Report results
        var sb = new System.Text.StringBuilder();
        if (created.Count > 0)
            sb.AppendLine($"Created {created.Count} view(s): {string.Join(", ", created)}");
        if (overwritten.Count > 0)
            sb.AppendLine($"Overwritten {overwritten.Count} view(s): {string.Join(", ", overwritten)}");
        if (skipped.Count > 0)
            sb.AppendLine($"Skipped {skipped.Count} already-existing view(s): {string.Join(", ", skipped)}");

        TaskDialog.Show("SuperVibes 4D — Create Level Views", sb.ToString());
        return Result.Succeeded;
    }
}
