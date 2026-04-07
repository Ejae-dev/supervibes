using Autodesk.Revit.DB;
using System.Collections.Generic;
using System.ComponentModel;

namespace SuperVibes4D.Models;

/// <summary>
/// Options for creating per-level section-boxed 3D views.
/// Populated by <see cref="SuperVibes4D.UI.LevelViewOptionsWindow"/>.
/// </summary>
public class LevelViewOptions
{
    public List<ElementId> SelectedLevelIds { get; set; } = [];

    // Section box
    public double ZBottomOffsetFt   { get; set; } = -1.0;
    public double ZTopOffsetFt      { get; set; } = -1.0;
    public double XYPaddingFt       { get; set; } = 100.0;

    // View appearance
    public ViewDetailLevel DetailLevel   { get; set; } = ViewDetailLevel.Medium;
    public DisplayStyle    VisualStyle   { get; set; } = DisplayStyle.ShadingWithEdges;
    public bool            OverwriteExisting { get; set; } = false;

    // Base view
    public bool   CreateBaseViews   { get; set; } = true;
    public string ViewTemplateName  { get; set; } = "";

    // Additional template variants — each creates a copy per level named L##_SUFFIX
    public List<ViewVariant> ViewVariants { get; set; } = [];
}

/// <summary>
/// One additional view copy per level, named {LevelCode}_{Suffix},
/// with the specified view template applied.
/// </summary>
public class ViewVariant : INotifyPropertyChanged
{
    private bool   _isEnabled    = true;
    private string _suffix       = "";
    private string _templateName = "";

    public bool IsEnabled
    {
        get => _isEnabled;
        set { _isEnabled = value; OnChanged(nameof(IsEnabled)); }
    }
    public string Suffix
    {
        get => _suffix;
        set { _suffix = value; OnChanged(nameof(Suffix)); }
    }
    public string TemplateName
    {
        get => _templateName;
        set { _templateName = value; OnChanged(nameof(TemplateName)); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged(string n)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
