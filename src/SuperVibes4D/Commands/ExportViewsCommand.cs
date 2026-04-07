using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using SuperVibes4D.UI;
using System.IO;

namespace SuperVibes4D.Commands;

/// <summary>
/// Feature 4 — Exports selected 3D views as PNG images with a sequential
/// construction-order prefix in the filename.
///
/// Export filename format:
///   {GlobalSeq:D2}_{LevelCode}_{DisciplineNum:D2}_{SubTypeNum:D2}_{Description}.png
///
/// Examples
///   01_L01_01_00_STRC.png        (all structural, level 01, first in sequence)
///   02_L01_02_01_CURTAIN WALL.png
///
/// The user configures the export order and metadata through ExportViewsWindow.
/// Images are written to a user-selected output folder.
/// </summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class ExportViewsCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var doc   = commandData.Application.ActiveUIDocument.Document;
        var uiApp = commandData.Application;

        // ── Collect all non-template 3D views ─────────────────────────────
        var views = new FilteredElementCollector(doc)
            .OfClass(typeof(View3D))
            .Cast<View3D>()
            .Where(v => !v.IsTemplate)
            .OrderBy(v => v.Name)
            .ToList();

        if (views.Count == 0)
        {
            TaskDialog.Show("SuperVibes 4D", "No 3D views found in the document.");
            return Result.Cancelled;
        }

        // ── Show export configuration dialog ──────────────────────────────
        var dialog = new ExportViewsWindow(views);
        if (dialog.ShowDialog() != true) return Result.Cancelled;

        string outputFolder  = dialog.OutputFolder;
        var exportItems      = dialog.ExportItems; // ordered list of ExportViewItem

        if (exportItems.Count == 0 || string.IsNullOrWhiteSpace(outputFolder))
        {
            TaskDialog.Show("SuperVibes 4D", "No views selected for export.");
            return Result.Cancelled;
        }

        Directory.CreateDirectory(outputFolder);

        // ── Export each view ──────────────────────────────────────────────
        var exported  = new List<string>();
        var failed    = new List<string>();

        int globalSeq = 1;
        foreach (var item in exportItems)
        {
            if (!item.Include) continue;

            string fileName = BuildFileName(globalSeq, item);
            string filePath = Path.Combine(outputFolder, fileName);

            try
            {
                ExportViewAsPng(doc, item.View, filePath);
                exported.Add(fileName);
            }
            catch (Exception ex)
            {
                failed.Add($"{fileName}: {ex.Message}");
            }

            globalSeq++;
        }

        // ── Report ────────────────────────────────────────────────────────
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Exported {exported.Count} view(s) to:\n{outputFolder}");
        if (failed.Count > 0)
            sb.AppendLine($"\nFailed ({failed.Count}):\n  " + string.Join("\n  ", failed));

        TaskDialog.Show("SuperVibes 4D — Export Views", sb.ToString());
        return Result.Succeeded;
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds the export filename from the item metadata.
    /// Format: {seq:D2}_{levelCode}_{disc:D2}_{sub:D2}_{description}.png
    /// </summary>
    private static string BuildFileName(int globalSeq, ExportViewItem item)
    {
        string seq  = globalSeq.ToString("D2");
        string disc = item.DisciplineCode.PadLeft(2, '0');
        string sub  = item.SubTypeCode.PadLeft(2, '0');
        string desc = SanitizeFileName(item.Description.ToUpperInvariant());
        string level = item.LevelCode;

        return $"{seq}_{level}_{disc}_{sub}_{desc}.png";
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Concat(name.Select(c => invalid.Contains(c) ? '_' : c)).Trim();
    }

    /// <summary>
    /// Exports a single 3D view to a PNG file using Revit's image-export API.
    /// </summary>
    private static void ExportViewAsPng(Document doc, View3D view, string filePath)
    {
        // Revit's ExportImage API writes to a folder with a Revit-chosen name,
        // so we export to a temp name then rename.
        string tempBase  = Path.Combine(Path.GetTempPath(), $"4DExport_{view.Id.Value}");
        string tempFile  = tempBase + ".png";

        var opts = new ImageExportOptions
        {
            ExportRange       = ExportRange.SetOfViews,
            FilePath          = tempBase,                         // Revit appends extension
            HLRandWFViewsFileType = ImageFileType.PNG,
            ShadowViewsFileType   = ImageFileType.PNG,
            ImageResolution   = ImageResolution.DPI_150,
            PixelSize         = 1920,
            FitDirection      = FitDirectionType.Horizontal,
            ZoomType          = ZoomFitType.FitToPage,
        };
        opts.SetViewsAndSheets(new List<ElementId> { view.Id });

        doc.ExportImage(opts);

        // Revit may suffix the name; locate the actual file
        string? actualFile = FindExportedFile(tempBase);
        if (actualFile == null)
            throw new FileNotFoundException($"Revit did not produce an output file for view '{view.Name}'.");

        if (File.Exists(filePath)) File.Delete(filePath);
        File.Move(actualFile, filePath);
    }

    /// <summary>
    /// Revit appends a suffix to the export filename; this locates it.
    /// </summary>
    private static string? FindExportedFile(string basePath)
    {
        string folder = Path.GetDirectoryName(basePath)!;
        string stem   = Path.GetFileName(basePath);

        return Directory.EnumerateFiles(folder, $"{stem}*.png")
            .OrderByDescending(File.GetLastWriteTime)
            .FirstOrDefault();
    }
}
