using Autodesk.Revit.DB;
using System.Collections.Generic;

namespace SuperVibes4D.Models;

/// <summary>
/// Options for creating per-level section-boxed 3D views.
/// Populated by <see cref="SuperVibes4D.UI.LevelViewOptionsWindow"/>.
/// </summary>
public class LevelViewOptions
{
    public List<ElementId> SelectedLevelIds { get; set; } = [];
    public double ZBottomOffsetFt  { get; set; } = -1.0;
    public double ZTopOffsetFt     { get; set; } = -1.0;
    public double XYPaddingFt      { get; set; } = 10.0;
    public string ViewTemplateName { get; set; } = "4D_Default";
    public bool   OverwriteExisting { get; set; } = false;
    public ViewDetailLevel DetailLevel  { get; set; } = ViewDetailLevel.Medium;
    public DisplayStyle    VisualStyle  { get; set; } = DisplayStyle.ShadingWithEdges;
}
