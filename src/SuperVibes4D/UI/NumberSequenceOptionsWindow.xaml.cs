using System.Windows;

namespace SuperVibes4D.UI;

/// <summary>
/// Options dialog for the Number Sequence command — lets the user configure
/// how many floors each discipline leads the next in the construction wave.
/// </summary>
public partial class NumberSequenceOptionsWindow : Window
{
    public int EnvelopeLead     { get; private set; } = 4;
    public int ArchitecturalLead { get; private set; } = 2;
    public int MepLead           { get; private set; } = 2;

    public NumberSequenceOptionsWindow()
    {
        InitializeComponent();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (!TryParsePositiveInt(TbEnvelopeLead, "Structure → Envelope lead", out int env)) return;
        if (!TryParsePositiveInt(TbArchLead,     "Envelope → Architectural lead", out int arch)) return;
        if (!TryParsePositiveInt(TbMepLead,      "Architectural → MEP lead", out int mep)) return;

        EnvelopeLead      = env;
        ArchitecturalLead = arch;
        MepLead           = mep;

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private static bool TryParsePositiveInt(System.Windows.Controls.TextBox tb, string label, out int value)
    {
        if (int.TryParse(tb.Text.Trim(), out value) && value >= 0)
            return true;
        MessageBox.Show($"'{label}' must be a non-negative integer.",
            "SuperVibes 4D", MessageBoxButton.OK, MessageBoxImage.Warning);
        tb.Focus();
        return false;
    }
}
