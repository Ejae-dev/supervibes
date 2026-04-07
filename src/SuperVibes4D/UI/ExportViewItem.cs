using Autodesk.Revit.DB;
using System.ComponentModel;

namespace SuperVibes4D.UI;

/// <summary>
/// Represents one row in the Export Views dialog grid.
/// Binds to the DataGrid and carries all metadata needed to build the export filename.
/// </summary>
public class ExportViewItem : INotifyPropertyChanged
{
    public View3D View { get; }

    private bool _include = true;
    public bool Include
    {
        get => _include;
        set { _include = value; OnChanged(nameof(Include)); }
    }

    /// <summary>The original 3D view name (e.g. "L01_STRC").</summary>
    public string ViewName => View.Name;

    private string _levelCode = "L01";
    /// <summary>Level code segment (e.g. "L01", "B02").</summary>
    public string LevelCode
    {
        get => _levelCode;
        set { _levelCode = value; OnChanged(nameof(LevelCode)); OnChanged(nameof(ExportFileName)); }
    }

    private string _disciplineCode = "01";
    /// <summary>
    /// Two-digit discipline code:
    ///   01=Structural  02=Arch  03=Fire  04=Plumbing  05=HVAC  06=Electrical
    ///   00=All / mixed
    /// </summary>
    public string DisciplineCode
    {
        get => _disciplineCode;
        set { _disciplineCode = value; OnChanged(nameof(DisciplineCode)); OnChanged(nameof(ExportFileName)); }
    }

    private string _subTypeCode = "00";
    /// <summary>
    /// Sub-type code within the discipline.
    /// "00" means all sub-types are included.
    /// </summary>
    public string SubTypeCode
    {
        get => _subTypeCode;
        set { _subTypeCode = value; OnChanged(nameof(SubTypeCode)); OnChanged(nameof(ExportFileName)); }
    }

    private string _description = "";
    public string Description
    {
        get => _description;
        set { _description = value; OnChanged(nameof(Description)); OnChanged(nameof(ExportFileName)); }
    }

    /// <summary>Live preview of the export filename (without the leading sequence number).</summary>
    public string ExportFileName =>
        $"##_{LevelCode}_{DisciplineCode.PadLeft(2,'0')}_{SubTypeCode.PadLeft(2,'0')}_{Description.ToUpperInvariant()}.png";

    public ExportViewItem(View3D view)
    {
        View = view;
        // Auto-populate from the view name
        AutoPopulate(view.Name);
    }

    /// <summary>
    /// Tries to pre-fill LevelCode, DisciplineCode, SubTypeCode, and Description
    /// from a view named like "L01_ARCH" or "L01_01_02_CURTAIN WALL".
    /// </summary>
    private void AutoPopulate(string name)
    {
        var parts = name.Split('_');

        // Level code
        if (parts.Length >= 1 && parts[0].Length == 3)
            _levelCode = parts[0];

        // If view was created with numeric discipline/subtype codes, pick them up
        if (parts.Length >= 4 &&
            int.TryParse(parts[1], out _) &&
            int.TryParse(parts[2], out _))
        {
            _disciplineCode = parts[1].PadLeft(2, '0');
            _subTypeCode    = parts[2].PadLeft(2, '0');
            _description    = string.Join("_", parts.Skip(3));
        }
        else if (parts.Length >= 2)
        {
            // e.g. L01_ARCH → description = ARCH
            _description = string.Join("_", parts.Skip(1));
        }
        else
        {
            _description = name;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged(string name)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
