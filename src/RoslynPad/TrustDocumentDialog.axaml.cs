using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DialogHostAvalonia;
using RoslynPad.UI;

namespace RoslynPad;

[Export(typeof(ITrustDocumentDialog))]
internal partial class TrustDocumentDialog : UserControl, ITrustDocumentDialog
{
    // Documents restored at startup can each ask at once, and the dialog host shows one dialog at a time.
    private static readonly SemaphoreSlim s_showLock = new(1, 1);

    public TrustDocumentDialog()
    {
        InitializeComponent();
    }

    public string? DocumentName { get; set; }

    public bool IsTrusted { get; private set; }

    public async Task ShowAsync()
    {
        // The name comes from the downloaded file: strip line breaks and bidi overrides so it can't
        // reshape the warning, and keep it on one trimmed line.
        DocumentNameText.Text = string.Concat(DocumentName?.Where(c =>
            !char.IsControl(c) && char.GetUnicodeCategory(c) != UnicodeCategory.Format) ?? []);

        await s_showLock.WaitAsync().ConfigureAwait(true);
        try
        {
            await DialogHost.Show(this, MainWindow.DialogHostIdentifier).ConfigureAwait(true);
        }
        finally
        {
            s_showLock.Release();
        }
    }

    public void Close()
    {
        if (DialogHost.IsDialogOpen(MainWindow.DialogHostIdentifier))
        {
            DialogHost.Close(MainWindow.DialogHostIdentifier);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private void Trust_Click(object? sender, RoutedEventArgs e)
    {
        IsTrusted = true;
        Close();
    }

    private void DoNotTrust_Click(object? sender, RoutedEventArgs e) => Close();
}
