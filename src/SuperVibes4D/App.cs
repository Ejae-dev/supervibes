using Autodesk.Revit.UI;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;

namespace SuperVibes4D;

/// <summary>
/// Entry point for the SuperVibes 4D plugin.
/// Builds the ribbon tab with all four feature panels.
/// </summary>
public class App : IExternalApplication
{
    public Result OnStartup(UIControlledApplication application)
    {
        try
        {
            string tabName = "SuperVibes 4D";
            application.CreateRibbonTab(tabName);

            string assemblyPath = Assembly.GetExecutingAssembly().Location;

            // ── Panel 1: Views ────────────────────────────────────────────
            var viewsPanel = application.CreateRibbonPanel(tabName, "Views");

            viewsPanel.AddItem(new PushButtonData(
                "CreateLevelViews",
                "Create\nLevel Views",
                assemblyPath,
                "SuperVibes4D.Commands.CreateLevelViewsCommand")
            {
                ToolTip = "Creates a section-boxed 3D view for each level, named L01, L02 … (or B01 for basement levels).",
                LargeImage = LoadPng("create_views_32.png")
            });

            viewsPanel.AddSeparator();

            viewsPanel.AddItem(new PushButtonData(
                "CreateWorksetViews",
                "Create Workset\n/ Link Views",
                assemblyPath,
                "SuperVibes4D.Commands.CreateWorksetViewsCommand")
            {
                ToolTip = "Copies level views and applies workset or linked-model isolation per variant (e.g. L01_ARCH, L01_STRC).",
                LargeImage = LoadPng("workset_views_32.png")
            });

            // ── Panel 2: Sequence ─────────────────────────────────────────
            var seqPanel = application.CreateRibbonPanel(tabName, "Sequence");

            seqPanel.AddItem(new PushButtonData(
                "AssignSequenceCodes",
                "Assign\nSequence Codes",
                assemblyPath,
                "SuperVibes4D.Commands.AssignSequenceCodesCommand")
            {
                ToolTip = "Opens the Sequence Manager to assign 4D_Sequence_Code parameters to elements (e.g. L01_01_01_Floors).",
                LargeImage = LoadPng("sequence_codes_32.png")
            });

            seqPanel.AddSeparator();

            seqPanel.AddItem(new PushButtonData(
                "NumberSequence",
                "Number\nSequence",
                assemblyPath,
                "SuperVibes4D.Commands.NumberSequenceCommand")
            {
                ToolTip = "Reads 4D_Sequence_Code on all elements and writes sequential integers into 4D_Sequence_Number.",
                LargeImage = LoadPng("number_seq_32.png")
            });

            // ── Panel 3: Export ───────────────────────────────────────────
            var exportPanel = application.CreateRibbonPanel(tabName, "Export");

            exportPanel.AddItem(new PushButtonData(
                "ExportViews",
                "Export\nViews",
                assemblyPath,
                "SuperVibes4D.Commands.ExportViewsCommand")
            {
                ToolTip = "Exports selected 3D views as PNG images, prepending a sequential construction-order number to each filename.",
                LargeImage = LoadPng("export_views_32.png")
            });

            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            TaskDialog.Show("SuperVibes 4D – Startup Error", ex.Message);
            return Result.Failed;
        }
    }

    public Result OnShutdown(UIControlledApplication application) => Result.Succeeded;

    /// <summary>
    /// Attempts to load a bundled PNG from the same folder as the DLL.
    /// Returns null (no icon) gracefully when the file is absent.
    /// </summary>
    private static BitmapImage? LoadPng(string fileName)
    {
        try
        {
            string folder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
            string path = Path.Combine(folder, "Icons", fileName);
            if (!File.Exists(path)) return null;
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            return bmp;
        }
        catch { return null; }
    }
}
