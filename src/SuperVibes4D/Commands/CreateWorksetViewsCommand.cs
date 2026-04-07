using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using SuperVibes4D.UI;

namespace SuperVibes4D.Commands;

/// <summary>
/// Feature 2 — Creates per-variant copies of the level section-box views.
///
/// Each variant isolates either a workset or a linked model, and is named:
///   {LevelCode}_{UserSuffix}   e.g. "L01_ARCH", "L02_STRC"
///
/// The user configures variants through the WorksetViewsWindow WPF dialog.
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class CreateWorksetViewsCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var doc  = commandData.Application.ActiveUIDocument.Document;
        var uiDoc = commandData.Application.ActiveUIDocument;

        // ── Collect base level views (L## / B##) ─────────────────────────
        var baseViews = new FilteredElementCollector(doc)
            .OfClass(typeof(View3D))
            .Cast<View3D>()
            .Where(v => !v.IsTemplate && IsBaseLevelView(v.Name))
            .OrderBy(v => v.Name)
            .ToList();

        if (baseViews.Count == 0)
        {
            TaskDialog.Show("SuperVibes 4D",
                "No base level views found (L01, L02 … or B01 …).\n" +
                "Run 'Create Level Views' first.");
            return Result.Cancelled;
        }

        // ── Collect worksets ──────────────────────────────────────────────
        List<Workset> worksets = [];
        if (doc.IsWorkshared)
        {
            worksets = new FilteredWorksetCollector(doc)
                .OfKind(WorksetKind.UserWorkset)
                .ToWorksets()
                .OrderBy(w => w.Name)
                .ToList();
        }

        // ── Collect linked model instances ────────────────────────────────
        var linkInstances = new FilteredElementCollector(doc)
            .OfClass(typeof(RevitLinkInstance))
            .Cast<RevitLinkInstance>()
            .OrderBy(l => l.Name)
            .ToList();

        // ── Collect view templates ────────────────────────────────────────
        var templates = new FilteredElementCollector(doc)
            .OfClass(typeof(View3D))
            .Cast<View3D>()
            .Where(v => v.IsTemplate)
            .Select(v => v.Name)
            .OrderBy(n => n)
            .ToList();
        templates.Insert(0, "(none)");

        // ── Show dialog ───────────────────────────────────────────────────
        var dialog = new WorksetViewsWindow(worksets, linkInstances, templates);
        if (dialog.ShowDialog() != true) return Result.Cancelled;

        var variants = dialog.Variants; // list of WorksetViewVariant

        if (variants.Count == 0)
        {
            TaskDialog.Show("SuperVibes 4D", "No variants configured. Nothing created.");
            return Result.Cancelled;
        }

        // ── Create views ──────────────────────────────────────────────────
        var created = new List<string>();
        var skipped = new List<string>();

        using var tx = new Transaction(doc, "4D: Create Workset / Link Views");
        tx.Start();

        foreach (var baseView in baseViews)
        {
            foreach (var variant in variants)
            {
                string newName = $"{baseView.Name}_{variant.Suffix}";

                bool exists = new FilteredElementCollector(doc)
                    .OfClass(typeof(View3D))
                    .Cast<View3D>()
                    .Any(v => !v.IsTemplate && v.Name == newName);

                if (exists) { skipped.Add(newName); continue; }

                // Duplicate the base view (not as dependent)
                var newViewId = baseView.Duplicate(ViewDuplicateOption.Duplicate);
                var newView   = (View3D)doc.GetElement(newViewId);
                newView.Name  = newName;

                // Re-apply section box from base (Duplicate preserves it, but be explicit)
                var sectionBox = baseView.GetSectionBox();
                newView.SetSectionBox(sectionBox);
                newView.IsSectionBoxActive = true;

                // Apply workset / link visibility
                ApplyIsolation(doc, newView, variant);

                // Apply view template
                if (!string.IsNullOrEmpty(variant.TemplateName) && variant.TemplateName != "(none)")
                {
                    var tmpl = new FilteredElementCollector(doc)
                        .OfClass(typeof(View3D))
                        .Cast<View3D>()
                        .FirstOrDefault(v => v.IsTemplate && v.Name == variant.TemplateName);

                    if (tmpl != null)
                        newView.ViewTemplateId = tmpl.Id;
                }

                created.Add(newName);
            }
        }

        tx.Commit();

        var sb = new System.Text.StringBuilder();
        if (created.Count > 0)
            sb.AppendLine($"Created {created.Count} view(s):\n  " + string.Join("\n  ", created));
        if (skipped.Count > 0)
            sb.AppendLine($"\nSkipped {skipped.Count} already-existing view(s):\n  " + string.Join("\n  ", skipped));

        TaskDialog.Show("SuperVibes 4D — Workset Views", sb.ToString());
        return Result.Succeeded;
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    /// <summary>Base views match the pattern L## or B## (exactly 3 chars).</summary>
    private static bool IsBaseLevelView(string name)
    {
        if (name.Length != 3) return false;
        if (name[0] != 'L' && name[0] != 'B') return false;
        return char.IsDigit(name[1]) && char.IsDigit(name[2]);
    }

    private static void ApplyIsolation(Document doc, View3D view, WorksetViewVariant variant)
    {
        switch (variant.IsolationType)
        {
            case IsolationType.Workset:
                ApplyWorksetIsolation(doc, view, variant.WorksetId);
                break;

            case IsolationType.LinkedModel:
                ApplyLinkIsolation(doc, view, variant.LinkedModelId);
                break;
        }
    }

    private static void ApplyWorksetIsolation(Document doc, View3D view, WorksetId targetId)
    {
        if (!doc.IsWorkshared) return;

        var allWorksets = new FilteredWorksetCollector(doc)
            .OfKind(WorksetKind.UserWorkset)
            .ToWorksets();

        foreach (var ws in allWorksets)
        {
            var visibility = ws.Id.IntegerValue == targetId.IntegerValue
                ? WorksetVisibility.Visible
                : WorksetVisibility.Hidden;
            view.SetWorksetVisibility(ws.Id, visibility);
        }
    }

    private static void ApplyLinkIsolation(Document doc, View3D view, ElementId targetLinkId)
    {
        // Collect all link instances
        var allLinks = new FilteredElementCollector(doc)
            .OfClass(typeof(RevitLinkInstance))
            .ToElementIds()
            .ToList();

        // Hide all links except the target
        // ElementId.Value is long in Revit 2025 — do NOT use the deprecated .IntegerValue
        var toHide = allLinks.Where(id => id.Value != targetLinkId.Value).ToList();
        if (toHide.Count > 0)
            view.HideElements(toHide);

        // Ensure the target link is visible (unhide in case it was hidden before)
        var toShow = allLinks.Where(id => id.Value == targetLinkId.Value).ToList();
        if (toShow.Count > 0)
            view.UnhideElements(toShow);

        // Also hide all worksets of the host model to only show link content
        if (doc.IsWorkshared)
        {
            var allWorksets = new FilteredWorksetCollector(doc)
                .OfKind(WorksetKind.UserWorkset)
                .ToWorksets();
            foreach (var ws in allWorksets)
                view.SetWorksetVisibility(ws.Id, WorksetVisibility.Hidden);
        }
    }
}
