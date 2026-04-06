using Autodesk.Revit.DB;
using SuperVibes4D.Models;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SuperVibes4D.UI;

/// <summary>
/// Dialog for configuring per-level 3D view creation options.
/// </summary>
public partial class LevelViewOptionsWindow : Window
{
    private readonly List<Level> _levels;
    private readonly List<CheckBox> _levelCheckBoxes = [];

    /// <summary>
    /// The options selected by the user; populated when the dialog returns true.
    /// </summary>
    public LevelViewOptions Options { get; private set; } = new();

    public LevelViewOptionsWindow(List<Level> levels, List<string> availableTemplates)
    {
        _levels = levels;
        InitializeComponent();

        // Populate level checkboxes — all checked by default
        foreach (var lv in levels)
        {
            var cb = new CheckBox
            {
                Content    = lv.Name,
                IsChecked  = true,
                Foreground = System.Windows.Media.Brushes.White,
                Margin     = new Thickness(0, 2, 0, 2),
                Tag        = lv.Id
            };
            _levelCheckBoxes.Add(cb);
            LevelsPanel.Children.Add(cb);
        }

        // Populate template dropdown — first item is empty (none)
        CbViewTemplate.Items.Add("");
        foreach (var name in availableTemplates)
            CbViewTemplate.Items.Add(name);
        CbViewTemplate.SelectedIndex = 0;

        UpdateStatus();
    }

    // ── Select All / None toggle ──────────────────────────────────────────

    private void SelectToggle_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        bool anyUnchecked = _levelCheckBoxes.Any(cb => cb.IsChecked != true);
        foreach (var cb in _levelCheckBoxes)
            cb.IsChecked = anyUnchecked;
        UpdateStatus();
    }

    // ── Status ────────────────────────────────────────────────────────────

    private void UpdateStatus()
    {
        int selected = _levelCheckBoxes.Count(cb => cb.IsChecked == true);
        TbStatus.Text = $"{selected} of {_levelCheckBoxes.Count} levels selected";
    }

    // ── Validation helpers ────────────────────────────────────────────────

    private bool TryParseDouble(TextBox tb, string label, out double value)
    {
        if (double.TryParse(tb.Text.Trim(), out value))
            return true;
        MessageBox.Show($"'{label}' must be a valid number (e.g. -1.0).",
            "SuperVibes 4D", MessageBoxButton.OK, MessageBoxImage.Warning);
        tb.Focus();
        return false;
    }

    // ── Button handlers ───────────────────────────────────────────────────

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        // Validate numeric inputs
        if (!TryParseDouble(TbZBottom, "Z Bottom Offset", out double zBottom)) return;
        if (!TryParseDouble(TbZTop,    "Z Top Offset",    out double zTop))    return;
        if (!TryParseDouble(TbXYPad,   "XY Padding",      out double xyPad))   return;

        var selectedIds = _levelCheckBoxes
            .Where(cb => cb.IsChecked == true)
            .Select(cb => (ElementId)cb.Tag)
            .ToList();

        if (selectedIds.Count == 0)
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
            ViewTemplateName  = (CbViewTemplate.Text ?? string.Empty).Trim(),
            OverwriteExisting = ChkOverwrite.IsChecked == true,
            DetailLevel       = MapDetailLevel(CbDetailLevel.SelectedIndex),
            VisualStyle       = MapVisualStyle(CbVisualStyle.SelectedIndex),
        };

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    // ── Enum mapping ─────────────────────────────────────────────────────

    private static ViewDetailLevel MapDetailLevel(int index) => index switch
    {
        0 => ViewDetailLevel.Coarse,
        2 => ViewDetailLevel.Fine,
        _ => ViewDetailLevel.Medium,  // default index 1
    };

    private static DisplayStyle MapVisualStyle(int index) => index switch
    {
        0 => DisplayStyle.Wireframe,
        1 => DisplayStyle.HLR,
        2 => DisplayStyle.Shading,
        4 => DisplayStyle.ConsistentColors,
        5 => DisplayStyle.Realistic,
        _ => DisplayStyle.ShadingWithEdges,  // default index 3
    };
}
