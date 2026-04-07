using Autodesk.Revit.DB;
using SuperVibes4D.Helpers;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;

namespace SuperVibes4D.UI;

/// <summary>
/// Sequence Manager dialog — lets the user review, reorder, and activate
/// construction sequence groups before codes are written to the model.
/// </summary>
public partial class SequenceManagerWindow : Window
{
    private readonly List<Level> _levels;
    private readonly ObservableCollection<SequenceRow> _rows = [];

    /// <summary>
    /// The ordered, active sequence groups returned to the command.
    /// </summary>
    public List<SequenceHelper.SequenceGroup> ActiveGroups { get; private set; } = [];

    public SequenceManagerWindow(List<Level> levels, List<SequenceHelper.SequenceGroup> groups)
    {
        _levels = levels;
        InitializeComponent();
        DgGroups.ItemsSource = _rows;
        PopulateRows(groups);
        UpdateStatus();
    }

    // ── Population ─────────────────────────────────────────────────────

    private void PopulateRows(List<SequenceHelper.SequenceGroup> groups)
    {
        _rows.Clear();

        // Build one row per group — shown for "All Levels" (individual level
        // codes are applied at runtime per element).
        foreach (var g in groups)
        {
            var row = new SequenceRow(g);
            row.PropertyChanged += (_, _) => UpdateStatus();
            _rows.Add(row);
        }
    }

    private void UpdateStatus()
    {
        int active = _rows.Count(r => r.IsActive);
        TbStatus.Text = $"{active} of {_rows.Count} groups active";
    }

    // ── Button handlers ────────────────────────────────────────────────

    private void MoveUp_Click(object sender, RoutedEventArgs e)
    {
        int idx = DgGroups.SelectedIndex;
        if (idx <= 0) return;
        _rows.Move(idx, idx - 1);
        DgGroups.SelectedIndex = idx - 1;
    }

    private void MoveDown_Click(object sender, RoutedEventArgs e)
    {
        int idx = DgGroups.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count - 1) return;
        _rows.Move(idx, idx + 1);
        DgGroups.SelectedIndex = idx + 1;
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var r in _rows) r.IsActive = true;
    }

    private void DeselectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var r in _rows) r.IsActive = false;
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        ActiveGroups = _rows
            .Where(r => r.IsActive)
            .Select(r => r.Group)
            .ToList();

        if (ActiveGroups.Count == 0)
        {
            MessageBox.Show("No groups are active. Enable at least one group.",
                "SuperVibes 4D", MessageBoxButton.OK, MessageBoxImage.Warning);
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

    // ── Inner row ─────────────────────────────────────────────────────

    public class SequenceRow : INotifyPropertyChanged
    {
        public SequenceHelper.SequenceGroup Group { get; }

        private bool _isActive = true;
        public bool IsActive
        {
            get => _isActive;
            set { _isActive = value; OnChanged(nameof(IsActive)); OnChanged(nameof(CodePreview)); }
        }

        private string _itemName;
        public string ItemName
        {
            get => _itemName;
            set { _itemName = value; OnChanged(nameof(ItemName)); OnChanged(nameof(CodePreview)); }
        }

        public string LevelDisplay       => "All levels";
        public string DisciplineDisplay  => $"{Group.DisciplineCode} – {Group.DisciplineName}";
        public string SequenceCode       => Group.SequenceCode;
        public string CodePreview        => $"L##_{Group.DisciplineCode}_{Group.SequenceCode}_{ItemName}";

        public SequenceRow(SequenceHelper.SequenceGroup group)
        {
            Group     = group;
            _itemName = group.ItemName;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnChanged(string name)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
