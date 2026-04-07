using Autodesk.Revit.DB;
using SuperVibes4D.Models;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SuperVibes4D.UI;

/// <summary>
/// Dialog for configuring per-level 3D view creation options,
/// including multiple template variant copies per level.
/// </summary>
public partial class LevelViewOptionsWindow : Window
{
    private readonly List<Level> _levels;
    private readonly List<CheckBox> _levelCheckBoxes = [];
    private readonly ObservableCollection<ViewVariant> _variants = [];

    public LevelViewOptions Options { get; private set; } = new();

    public LevelViewOptionsWindow(List<Level> levels, List<string> availableTemplates)
    {
        _levels = levels;
        InitializeComponent();

        // Level checkboxes — all checked by default
        foreach (var lv in levels)
        {
            var cb = new CheckBox
            {
                Content   = lv.Name,
                IsChecked = true,
                Foreground = new SolidColorBrush(Color.FromRgb(0xCD, 0xD6, 0xF4)),
                Margin    = new Thickness(0, 2, 0, 2),
                Tag       = lv.Id,
            };
            cb.Checked   += (_, _) => UpdateStatus();
            cb.Unchecked += (_, _) => UpdateStatus();
            _levelCheckBoxes.Add(cb);
            LevelsPanel.Children.Add(cb);
        }

        // Template dropdowns
        CbBaseTemplate.Items.Add("");
        foreach (var t in availableTemplates)
        {
            CbBaseTemplate.Items.Add(t);
        }
        CbBaseTemplate.SelectedIndex = 0;

        // Variants grid
        DgVariants.ItemsSource = _variants;

        UpdateStatus();
    }

    // ── Level selection ────────────────────────────────────────────────────

    private void SelectAll_Click(object sender, MouseButtonEventArgs e)
    {
        foreach (var cb in _levelCheckBoxes) cb.IsChecked = true;
        UpdateStatus();
    }

    private void SelectNone_Click(object sender, MouseButtonEventArgs e)
    {
        foreach (var cb in _levelCheckBoxes) cb.IsChecked = false;
        UpdateStatus();
    }

    // ── Variant management ─────────────────────────────────────────────────

    private void AddVariant_Click(object sender, RoutedEventArgs e)
    {
        _variants.Add(new ViewVariant { IsEnabled = true, Suffix = "COPY", TemplateName = "" });
    }

    private void RemoveVariant_Click(object sender, RoutedEventArgs e)
    {
        if (DgVariants.SelectedItem is ViewVariant v)
            _variants.Remove(v);
    }

    // ── Status ─────────────────────────────────────────────────────────────

    private void UpdateStatus()
    {
        int sel = _levelCheckBoxes.Count(cb => cb.IsChecked == true);
        int varCount = _variants.Count(v => v.IsEnabled);
        int baseCount = (ChkCreateBase?.IsChecked == true) ? sel : 0;
        int total = baseCount + sel * varCount;
        TbStatus.Text = $"{sel} level(s) selected · {total} view(s) will be created";
    }

    // ── Validation ─────────────────────────────────────────────────────────

    private bool TryParseDouble(TextBox tb, string label, out double value)
    {
        if (double.TryParse(tb.Text.Trim(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out value))
            return true;
        MessageBox.Show($"'{label}' must be a valid number (e.g. -1.0 or 100).",
            "SuperVibes 4D", MessageBoxButton.OK, MessageBoxImage.Warning);
        tb.Focus();
        return false;
    }

    // ── OK / Cancel ────────────────────────────────────────────────────────

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (!TryParseDouble(TbZBottom, "Z Bottom Offset", out double zBottom)) return;
        if (!TryParseDouble(TbZTop,    "Z Top Offset",    out double zTop))    return;
        if (!TryParseDouble(TbXYPad,   "XY Padding",      out double xyPad))   return;

        var selectedIds = _levelCheckBoxes
            .Where(cb => cb.IsChecked == true)
            .Select(cb => (ElementId)cb.Tag)
            .ToList();

        if (selectedIds.Count == 0 && ChkCreateBase.IsChecked == true)
        {
            MessageBox.Show("Please select at least one level.",
                "SuperVibes 4D", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Options = new LevelViewOptions
        {
            SelectedLevelIds  = selectedIds,
            ZBottomOffsetFt   = zBottom,
            ZTopOffsetFt      = zTop,
            XYPaddingFt       = xyPad,
            CreateBaseViews   = ChkCreateBase.IsChecked == true,
            ViewTemplateName  = (CbBaseTemplate.Text ?? "").Trim(),
            OverwriteExisting = ChkOverwrite.IsChecked == true,
            DetailLevel       = MapDetailLevel(CbDetailLevel.SelectedIndex),
            VisualStyle       = MapVisualStyle(CbVisualStyle.SelectedIndex),
            ViewVariants      = _variants.ToList(),
        };

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    // ── Enum mapping ───────────────────────────────────────────────────────

    private static ViewDetailLevel MapDetailLevel(int i) => i switch
    {
        0 => ViewDetailLevel.Coarse,
        2 => ViewDetailLevel.Fine,
        _ => ViewDetailLevel.Medium,
    };

    private static DisplayStyle MapVisualStyle(int i) => i switch
    {
        0 => DisplayStyle.Wireframe,
        1 => DisplayStyle.HLR,
        2 => DisplayStyle.Shading,
        4 => DisplayStyle.ConsistentColors,
        5 => DisplayStyle.Realistic,
        _ => DisplayStyle.ShadingWithEdges,
    };
}
