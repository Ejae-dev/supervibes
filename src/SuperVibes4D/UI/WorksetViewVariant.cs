using Autodesk.Revit.DB;

namespace SuperVibes4D.UI;

public enum IsolationType { Workset, LinkedModel }

/// <summary>
/// Represents one view variant that the user wants created
/// (e.g. "ARCH" isolated to the ARCH workset).
/// </summary>
public class WorksetViewVariant
{
    public IsolationType IsolationType   { get; set; }
    public string        Suffix          { get; set; } = string.Empty;
    public string        TemplateName    { get; set; } = "(none)";

    // Workset isolation
    public WorksetId?    WorksetId       { get; set; }
    public string        WorksetName     { get; set; } = string.Empty;

    // Linked model isolation
    public ElementId?    LinkedModelId   { get; set; }
    public string        LinkedModelName { get; set; } = string.Empty;
}
