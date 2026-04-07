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
/// Feature 1 — Opens a configuration dialog and creates section-boxed 3D isometric
/// views for each selected level.
///
/// Supports:
///   • Base views named by level code (L01, B02, …)
///   • Multiple template variant copies per level (L01_ARCH, L01_STRC, …)
///   • Configurable section-box Z offsets, XY padding (defaults to grid extents + 100 ft)
///   • Per-view detail level and visual style
///   • Optional overwrite of existing views
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class CreateLevelViewsCommand : IExternalCommand
{
    private const double DefaultLevelHeightFt = 14.0;

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var doc = commandData.Application.ActiveUIDocument.Document;

        // Levels sorted by elevation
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

        // Existing 3D view templates for dropdowns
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

        // Active variants only
        var activeVariants = opts.ViewVariants.Where(v => v.IsEnabled).ToList();

        if (!opts.CreateBaseViews && activeVariants.Count == 0)
        {
            TaskDialog.Show("SuperVibes 4D",
                "Nothing to create: base views are disabled and no variants are enabled.");
            return Result.Cancelled;
        }

        var selectedIds = new HashSet<ElementId>(opts.SelectedLevelIds);
        var selectedLevels = levels.Where(l => selectedIds.Contains(l.Id)).ToList();

        if (selectedLevels.Count == 0)
        {
            TaskDialog.Show("SuperVibes 4D", "No levels selected.");
            return Result.Cancelled;
        }

        // 3D view family type
        var vft = new FilteredElementCollector(doc)
            .OfClass(typeof(ViewFamilyType))
            .Cast<ViewFamilyType>()
            .FirstOrDefault(t => t.ViewFamily == ViewFamily.ThreeDimensional);

        if (vft == null) { message = "No 3D view family type found."; return Result.Failed; }

        // XY extents — computed once from grid lines (or element boxes as fallback)
        var (xyMin, xyMax) = SectionBoxHelper.GetModelXYExtents(doc, opts.XYPaddingFt);

        var created     = new List<string>();
        var skipped     = new List<string>();
        var overwritten = new List<string>();

        using var tx = new Transaction(doc, "4D: Create Level Section-Box Views");
        tx.Start();

        foreach (var level in selectedLevels)
        {
            int fullIdx   = levels.IndexOf(level);
            var nextLevel = fullIdx + 1 < levels.Count ? levels[fullIdx + 1] : null;

            string levelCode = LevelNamingHelper.GetViewName(level.Name);
            double thisElev  = level.Elevation;
            double nextElev  = nextLevel?.Elevation ?? (thisElev + DefaultLevelHeightFt);

            var bb = new BoundingBoxXYZ
            {
                Min       = new XYZ(xyMin.X, xyMin.Y, thisElev + opts.ZBottomOffsetFt),
                Max       = new XYZ(xyMax.X, xyMax.Y, nextElev + opts.ZTopOffsetFt),
                Transform = Transform.Identity
            };

            // ── Base view ──────────────────────────────────────────────────────
            if (opts.CreateBaseViews)
            {
                CreateOrOverwrite(doc, vft, levelCode, bb, opts, opts.ViewTemplateName,
                    created, skipped, overwritten);
            }

            // ── Variant views ──────────────────────────────────────────────────
            foreach (var variant in activeVariants)
            {
                string suffix = variant.Suffix.Trim();
                if (string.IsNullOrEmpty(suffix)) suffix = "COPY";
                string variantName = $"{levelCode}_{suffix}";

                CreateOrOverwrite(doc, vft, variantName, bb, opts, variant.TemplateName,
                    created, skipped, overwritten);
            }
        }

        tx.Commit();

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

    // ─────────────────────────────────────────────────────────────────────────

    private static void CreateOrOverwrite(
        Document       doc,
        ViewFamilyType vft,
        string         viewName,
        BoundingBoxXYZ sectionBox,
        LevelViewOptions opts,
        string         templateName,
        List<string>   created,
        List<string>   skipped,
        List<string>   overwritten)
    {
        var existing = new FilteredElementCollector(doc)
            .OfClass(typeof(View3D))
            .Cast<View3D>()
            .FirstOrDefault(v => !v.IsTemplate && v.Name == viewName);

        if (existing != null)
        {
            if (!opts.OverwriteExisting) { skipped.Add(viewName); return; }
            doc.Delete(existing.Id);
            overwritten.Add(viewName);
        }
        else
        {
            created.Add(viewName);
        }

        var view = View3D.CreateIsometric(doc, vft.Id);
        view.Name         = viewName;
        view.DetailLevel  = opts.DetailLevel;
        view.DisplayStyle = opts.VisualStyle;

        view.SetSectionBox(sectionBox);
        view.IsSectionBoxActive = true;

        if (!string.IsNullOrWhiteSpace(templateName))
            SectionBoxHelper.ApplyTemplateByName(doc, view, templateName);
    }
}
