using Autodesk.Revit.DB;
using System.IO;

namespace SuperVibes4D.Helpers;

/// <summary>
/// Creates and retrieves the two shared parameters used by the 4D sequence feature.
///
///   4D_Sequence_Code    (text)    e.g. "L01_01_01_Floors"
///   4D_Sequence_Number  (integer) e.g. 1, 2, 3 …
///
/// If no shared-parameter file is currently set, a temporary one is created in
/// %TEMP% and registered with the Revit application for this session.
/// </summary>
public static class SharedParameterHelper
{
    public const string GroupName    = "4D Animation";
    public const string CodeParamName   = "4D_Sequence_Code";
    public const string NumberParamName = "4D_Sequence_Number";

    private static readonly BuiltInCategory[] SequenceCategories =
    [
        BuiltInCategory.OST_Floors,
        BuiltInCategory.OST_StructuralColumns,
        BuiltInCategory.OST_StructuralFraming,
        BuiltInCategory.OST_StructuralFoundation,
        BuiltInCategory.OST_Walls,
        BuiltInCategory.OST_CurtainWallPanels,
        BuiltInCategory.OST_CurtainWallMullions,
        BuiltInCategory.OST_Doors,
        BuiltInCategory.OST_Windows,
        BuiltInCategory.OST_Ceilings,
        BuiltInCategory.OST_Stairs,
        BuiltInCategory.OST_Roofs,
        BuiltInCategory.OST_DuctCurves,
        BuiltInCategory.OST_DuctFitting,
        BuiltInCategory.OST_DuctTerminal,
        BuiltInCategory.OST_MechanicalEquipment,
        BuiltInCategory.OST_PipeCurves,
        BuiltInCategory.OST_PipeFitting,
        BuiltInCategory.OST_Sprinklers,
        BuiltInCategory.OST_ElectricalEquipment,
        BuiltInCategory.OST_ElectricalFixtures,
        BuiltInCategory.OST_CableTray,
        BuiltInCategory.OST_Conduit,
        BuiltInCategory.OST_GenericModel,
        BuiltInCategory.OST_SpecialityEquipment,
    ];

    /// <summary>
    /// Ensures both parameters are bound to the document.
    /// Preserves the user's existing shared parameter file — switches to the
    /// bundled file only long enough to create the definitions, then restores.
    /// Returns true on success.
    /// </summary>
    public static bool EnsureParametersExist(Document doc)
    {
        var app = doc.Application;

        // Save whatever the user already has set
        string originalSpFile = app.SharedParametersFilename ?? string.Empty;

        try
        {
            // Point to our bundled definitions file
            SetBundledParamFile(app);

            var spFile = app.OpenSharedParameterFile()
                ?? throw new InvalidOperationException("Could not open the SuperVibes 4D shared parameter file.");

            var group = spFile.Groups.get_Item(GroupName)
                        ?? spFile.Groups.Create(GroupName);

            var categories = BuildCategorySet(doc);

            EnsureTextParam(doc, app, group, categories, CodeParamName);
            EnsureIntParam(doc, app, group, categories, NumberParamName);

            return true;
        }
        finally
        {
            // Always restore the user's original shared parameter file
            app.SharedParametersFilename = originalSpFile;
        }
    }

    // ── Internals ──────────────────────────────────────────────────────────

    private static void SetBundledParamFile(Autodesk.Revit.ApplicationServices.Application app)
    {
        string assemblyDir = Path.GetDirectoryName(
            System.Reflection.Assembly.GetExecutingAssembly().Location)!;
        string bundled = Path.Combine(assemblyDir, "Resources", "SuperVibes4D.SharedParameters.txt");

        if (File.Exists(bundled))
        {
            app.SharedParametersFilename = bundled;
            return;
        }

        // Fallback: write a minimal valid file from the known GUIDs
        string fallback = Path.Combine(Path.GetTempPath(), "SuperVibes4D_SharedParams.txt");
        if (!File.Exists(fallback))
        {
            File.WriteAllText(fallback,
                "# This is a Revit shared parameter file.\n" +
                "*META\tVERSION\tMINVERSION\nMETA\t2\t1\n" +
                "*GROUP\tID\tNAME\nGROUP\t1\t4D Animation\n" +
                "*PARAM\tGUID\tNAME\tDATATYPE\tDATACATEGORY\tGROUP\tVISIBLE\tDESCRIPTION\tUSERMODIFIABLE\tHIDEWHENNOVALUE\n" +
                "PARAM\tf1a2b3c4-d5e6-7890-abcd-ef1234567801\t4D_Sequence_Code\tTEXT\t\t1\t1\tConstruction sequence code\t1\t0\n" +
                "PARAM\tf1a2b3c4-d5e6-7890-abcd-ef1234567802\t4D_Sequence_Number\tINTEGER\t\t1\t1\tSequential construction order number\t1\t0\n");
        }

        app.SharedParametersFilename = fallback;
    }

    private static void EnsureTextParam(
        Document doc,
        Autodesk.Revit.ApplicationServices.Application app,
        DefinitionGroup group,
        CategorySet categories,
        string paramName)
    {
        if (IsAlreadyBound(doc, paramName)) return;

        var def = group.Definitions.get_Item(paramName)
                  ?? group.Definitions.Create(
                      new ExternalDefinitionCreationOptions(paramName, SpecTypeId.String.Text));

        var binding = app.Create.NewInstanceBinding(categories);
        doc.ParameterBindings.Insert(def, binding, GroupTypeId.IdentityData);
    }

    private static void EnsureIntParam(
        Document doc,
        Autodesk.Revit.ApplicationServices.Application app,
        DefinitionGroup group,
        CategorySet categories,
        string paramName)
    {
        if (IsAlreadyBound(doc, paramName)) return;

        var def = group.Definitions.get_Item(paramName)
                  ?? group.Definitions.Create(
                      new ExternalDefinitionCreationOptions(paramName, SpecTypeId.Int.Integer));

        var binding = app.Create.NewInstanceBinding(categories);
        doc.ParameterBindings.Insert(def, binding, GroupTypeId.IdentityData);
    }

    private static bool IsAlreadyBound(Document doc, string paramName)
    {
        var it = doc.ParameterBindings.ForwardIterator();
        while (it.MoveNext())
        {
            if (it.Key is InternalDefinition def && def.Name == paramName)
                return true;
            if (it.Key is ExternalDefinition ext && ext.Name == paramName)
                return true;
        }
        return false;
    }

    private static CategorySet BuildCategorySet(Document doc)
    {
        var set = doc.Application.Create.NewCategorySet();
        foreach (var bic in SequenceCategories)
        {
            try
            {
                var cat = doc.Settings.Categories.get_Item(bic);
                if (cat != null && cat.AllowsBoundParameters)
                    set.Insert(cat);
            }
            catch { /* category may not exist in this model */ }
        }
        return set;
    }

    /// <summary>Sets a string shared parameter value on an element.</summary>
    public static void SetCode(Element elem, string value)
        => SetStringParam(elem, CodeParamName, value);

    /// <summary>Sets an integer shared parameter value on an element.</summary>
    public static void SetNumber(Element elem, int value)
    {
        var p = elem.LookupParameter(NumberParamName);
        if (p != null && !p.IsReadOnly)
            p.Set(value);
    }

    public static string? GetCode(Element elem)
        => elem.LookupParameter(CodeParamName)?.AsString();

    public static int? GetNumber(Element elem)
    {
        var p = elem.LookupParameter(NumberParamName);
        return p != null ? (int?)p.AsInteger() : null;
    }

    private static void SetStringParam(Element elem, string name, string value)
    {
        var p = elem.LookupParameter(name);
        if (p != null && !p.IsReadOnly)
            p.Set(value);
    }
}
