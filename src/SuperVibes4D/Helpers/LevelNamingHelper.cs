using System.Text.RegularExpressions;

namespace SuperVibes4D.Helpers;

/// <summary>
/// Derives the three-character 4D view name from a Revit level name.
///
///   Prefix: "B" if the level name contains "Basement" (case-insensitive),
///           "L" otherwise.
///   Suffix: the first integer found in the name, zero-padded to two digits.
///
/// Examples
///   "Level 1"      → "L01"
///   "Level 10"     → "L10"
///   "Basement 1"   → "B01"
///   "Basement B2"  → "B02"
///   "Roof Level"   → "L00"  (no number → 0)
/// </summary>
public static class LevelNamingHelper
{
    private static readonly Regex _numberPattern = new Regex(@"\d+", RegexOptions.Compiled);

    public static string GetViewName(string levelName)
    {
        bool isBasement = levelName.IndexOf("Basement", StringComparison.OrdinalIgnoreCase) >= 0;
        string prefix = isBasement ? "B" : "L";

        var match = _numberPattern.Match(levelName);
        int number = match.Success ? int.Parse(match.Value) : 0;

        // Always two digits; numbers > 99 use their natural width (four chars total)
        string suffix = number.ToString("D2");
        return prefix + suffix;
    }
}
