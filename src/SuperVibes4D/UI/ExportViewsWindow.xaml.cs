using Autodesk.Revit.DB;
using System.Collections.ObjectModel;
using System.Windows;

namespace SuperVibes4D.UI;

/// <summary>
/// Code-behind for the Export Views dialog.
/// </summary>
public partial class ExportViewsWindow : Window
{
    private readonly ObservableCollection<ExportViewItem> _items = [];

    public string OutputFolder { get; private set; } = string.Empty;
    public List<ExportViewItem> ExportItems { get; private set; } = [];

    public ExportViewsWindow(IEnumerable<View3D> views)
    {
        InitializeComponent();

        foreach (var v in views)
            _items.Add(new ExportViewItem(v));

        DgViews.ItemsSource = _items;

        // Pre-fill output folder to Desktop
        TbFolder.Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
    }

    // ── Handlers ────────────────────────────────────────────────────────

    private void MoveUp_Click(object sender, RoutedEventArgs e)
    {
        int idx = DgViews.SelectedIndex;
        if (idx <= 0) return;
        _items.Move(idx, idx - 1);
        DgViews.SelectedIndex = idx - 1;
    }

    private void MoveDown_Click(object sender, RoutedEventArgs e)
    {
        int idx = DgViews.SelectedIndex;
        if (idx < 0 || idx >= _items.Count - 1) return;
        _items.Move(idx, idx + 1);
        DgViews.SelectedIndex = idx + 1;
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var i in _items) i.Include = true;
    }

    private void DeselectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var i in _items) i.Include = false;
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        // Use WPF FolderBrowserDialog equivalent via WinForms interop
        using var dlg = new System.Windows.Forms.FolderBrowserDialog
        {
            Description         = "Select export output folder",
            ShowNewFolderButton = true,
            SelectedPath        = TbFolder.Text
        };

        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            TbFolder.Text = dlg.SelectedPath;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        OutputFolder = TbFolder.Text.Trim();

        if (string.IsNullOrWhiteSpace(OutputFolder))
        {
            MessageBox.Show("Please select an output folder before exporting.",
                "SuperVibes 4D", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        ExportItems = _items.ToList(); // preserves user-defined order

        int included = ExportItems.Count(i => i.Include);
        if (included == 0)
        {
            MessageBox.Show("No views are selected. Check the ✓ column for the views you want to export.",
                "SuperVibes 4D", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
