using Autodesk.Revit.DB;

namespace SuperVibes4D.Helpers;

/// <summary>
/// Creates and configures section boxes for 3D views.
/// All Z values are in Revit internal units (decimal feet).
/// </summary>
public static class SectionBoxHelper
{
    /// <summary>
    /// Builds a BoundingBoxXYZ suitable for a level section box.
    ///
    /// Z extents
    ///   bottom = thisLevelElevation + zBottomOffsetFt  (negative value cuts into slab below → reveals the floor edge)
    ///   top    = nextLevelElevation + zTopOffsetFt     (negative value stops below the next slab → excludes it)
    ///
    /// X/Y extents use the model bounding box padded by <paramref name="xyPadFeet"/>.
    /// </summary>
    public static BoundingBoxXYZ BuildLevelSectionBox(
        Document doc,
        double thisLevelElevation,
        double nextLevelElevation,
        double xyPadFeet = 10.0,
        double zBottomOffsetFt = -1.0,
        double zTopOffsetFt = -1.0)
    {
        double zMin = thisLevelElevation + zBottomOffsetFt;
        double zMax = nextLevelElevation + zTopOffsetFt;

        var (xyMin, xyMax) = GetModelXYExtents(doc, xyPadFeet);

        // Transform must be Identity so coordinates are interpreted in world space.
        var bb = new BoundingBoxXYZ
        {
            Min       = new XYZ(xyMin.X, xyMin.Y, zMin),
            Max       = new XYZ(xyMax.X, xyMax.Y, zMax),
            Transform = Transform.Identity
        };
        return bb;
    }

    /// <summary>
    /// Returns the padded XY extents for a level section box.
    ///
    /// Strategy (in priority order):
    ///   1. Grid lines — most reliable footprint reference in any project.
    ///      Uses all grid endpoints, padded by <paramref name="xyPadFeet"/>.
    ///   2. Element bounding boxes — fallback when the model has no grids.
    ///   3. ±1 000 ft — last resort when the model is completely empty.
    /// </summary>
    public static (XYZ min, XYZ max) GetModelXYExtents(Document doc, double xyPadFeet)
    {
        double minX = double.MaxValue, minY = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue;
        bool found = false;

        // ── 1. Grid lines ────────────────────────────────────────────────────
        var grids = new FilteredElementCollector(doc)
            .OfClass(typeof(Grid))
            .Cast<Grid>()
            .ToList();

        foreach (var grid in grids)
        {
            var curve = grid.Curve;
            if (curve == null) continue;

            foreach (var pt in new[] { curve.GetEndPoint(0), curve.GetEndPoint(1) })
            {
                found = true;
                if (pt.X < minX) minX = pt.X;
                if (pt.Y < minY) minY = pt.Y;
                if (pt.X > maxX) maxX = pt.X;
                if (pt.Y > maxY) maxY = pt.Y;
            }
        }

        // ── 2. Element bounding boxes (fallback when no grids) ───────────────
        if (!found)
        {
            var elems = new FilteredElementCollector(doc)
                .WhereElementIsNotElementType()
                .ToElements();

            foreach (var e in elems)
            {
                var bb = e.get_BoundingBox(null);
                if (bb == null) continue;
                found = true;
                if (bb.Min.X < minX) minX = bb.Min.X;
                if (bb.Min.Y < minY) minY = bb.Min.Y;
                if (bb.Max.X > maxX) maxX = bb.Max.X;
                if (bb.Max.Y > maxY) maxY = bb.Max.Y;
            }
        }

        // ── 3. Empty model fallback ──────────────────────────────────────────
        if (!found)
            return (new XYZ(-1000, -1000, 0), new XYZ(1000, 1000, 0));

        return (
            new XYZ(minX - xyPadFeet, minY - xyPadFeet, 0),
            new XYZ(maxX + xyPadFeet, maxY + xyPadFeet, 0)
        );
    }

    /// <summary>
    /// Applies a named view template to a view.
    /// Silently skips if the template does not exist.
    /// </summary>
    public static void ApplyTemplateByName(Document doc, View view, string templateName)
    {
        var template = new FilteredElementCollector(doc)
            .OfClass(typeof(View))
            .Cast<View>()
            .FirstOrDefault(v => v.IsTemplate && v.Name == templateName);

        if (template != null)
            view.ViewTemplateId = template.Id;
    }
}
