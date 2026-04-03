using Autodesk.Revit.DB;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace SuperVibes4D.UI;

/// <summary>
/// Code-behind for the Workset / Linked-Model view creation dialog.
/// </summary>
public partial class WorksetViewsWindow : Window
{
    // ── Data passed in ──────────────────────────────────────────────────
    private readonly List<Workset>           _worksets;
    private readonly List<RevitLinkInstance> _links;
    private readonly List<string>            _templates;

    // ── Result exposed to caller ────────────────────────────────────────
    public List<WorksetViewVariant> Variants { get; } = [];

    // ── Internal grid rows ──────────────────────────────────────────────
    private readonly ObservableCollection<VariantRow> _rows = [];

    public WorksetViewsWindow(
        List<Workset>           worksets,
        List<RevitLinkInstance> links,
        List<string>            templates)
    {
        _worksets  = worksets;
        _links     = links;
        _templates = templates;

        InitializeComponent();

        DgVariants.ItemsSource = _rows;

        // Populate template combo
        foreach (var t in _templates) CbTemplate.Items.Add(t);
        CbTemplate.SelectedIndex = 0;

        // Default to workset mode
        RbWorkset.IsChecked = true;
        RefreshSourceCombo();
    }

    // ── Event handlers ──────────────────────────────────────────────────

    private void IsolationTypeChanged(object sender, RoutedEventArgs e) => RefreshSourceCombo();

    private void RefreshSourceCombo()
    {
        CbSource.Items.Clear();

        if (RbWorkset.IsChecked == true)
        {
            if (_worksets.Count == 0)
            {
                CbSource.Items.Add("(model is not workshared)");
                CbSource.IsEnabled = false;
            }
            else
            {
                CbSource.IsEnabled = true;
                foreach (var ws in _worksets) CbSource.Items.Add(ws.Name);
            }
        }
        else
        {
            if (_links.Count == 0)
            {
                CbSource.Items.Add("(no linked models found)");
                CbSource.IsEnabled = false;
            }
            else
            {
                CbSource.IsEnabled = true;
                foreach (var lnk in _links) CbSource.Items.Add(lnk.Name);
            }
        }

        CbSource.SelectedIndex = 0;
    }

    private void AddVariant_Click(object sender, RoutedEventArgs e)
    {
        if (CbSource.SelectedIndex < 0) return;

        string suffix   = TbSuffix.Text.Trim().ToUpperInvariant();
        string template = CbTemplate.SelectedItem as string ?? "(none)";

        if (string.IsNullOrWhiteSpace(suffix))
        {
            MessageBox.Show("Please enter a suffix for this variant.", "SuperVibes 4D",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        VariantRow row;

        if (RbWorkset.IsChecked == true)
        {
            var ws = _worksets[CbSource.SelectedIndex];
            row = new VariantRow
            {
                Include      = true,
                Suffix       = suffix,
                SourceName   = ws.Name,
                TemplateName = template,
                TypeLabel    = "Workset",
                WorksetId    = ws.Id,
            };
        }
        else
        {
            var lnk = _links[CbSource.SelectedIndex];
            row = new VariantRow
            {
                Include          = true,
                Suffix           = suffix,
                SourceName       = lnk.Name,
                TemplateName     = template,
                TypeLabel        = "Linked Model",
                LinkedModelId    = lnk.Id,
            };
        }

        _rows.Add(row);
    }

    private void RemoveVariant_Click(object sender, RoutedEventArgs e)
    {
        if (DgVariants.SelectedItem is VariantRow row)
            _rows.Remove(row);
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        var included = _rows.Where(r => r.Include).ToList();
        if (included.Count == 0)
        {
            MessageBox.Show("Add at least one variant before clicking 'Create Views'.",
                "SuperVibes 4D", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        foreach (var r in included)
        {
            Variants.Add(new WorksetViewVariant
            {
                IsolationType   = r.WorksetId != null ? IsolationType.Workset : IsolationType.LinkedModel,
                Suffix          = r.Suffix,
                TemplateName    = r.TemplateName,
                WorksetId       = r.WorksetId,
                WorksetName     = r.WorksetId != null ? r.SourceName : string.Empty,
                LinkedModelId   = r.LinkedModelId,
                LinkedModelName = r.LinkedModelId != null ? r.SourceName : string.Empty,
            });
        }

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    // ── Inner data class for DataGrid binding ────────────────────────────

    public class VariantRow : System.ComponentModel.INotifyPropertyChanged
    {
        private bool _include = true;
        public bool Include
        {
            get => _include;
            set { _include = value; OnChanged(nameof(Include)); }
        }

        public string  Suffix        { get; set; } = string.Empty;
        public string  SourceName    { get; set; } = string.Empty;
        public string  TemplateName  { get; set; } = "(none)";
        public string  TypeLabel     { get; set; } = string.Empty;

        // Only one of these will be set
        public WorksetId? WorksetId     { get; set; }
        public ElementId? LinkedModelId { get; set; }

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged(string name)
            => PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }
}
