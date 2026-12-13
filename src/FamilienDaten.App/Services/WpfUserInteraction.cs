using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using FamilienDaten.Core.ViewModels;
using Microsoft.Win32;

namespace FamilienDaten.App.Services;

public sealed class WpfUserInteraction : IUserInteraction
{
    private static readonly TimeSpan ClipboardLifetime = TimeSpan.FromSeconds(30);
    private DispatcherTimer? _clipboardTimer;

    /// <summary>Wird nach dem Kopieren ausgelöst (für die Statuszeile).</summary>
    public event Action<string>? Notify;

    public bool Confirm(string message, string title) =>
        MessageBox.Show(Application.Current.MainWindow, message, title,
            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    public string? PickImageFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Bild auswählen",
            Filter = "Bilder|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Alle Dateien|*.*",
        };
        return dialog.ShowDialog(Application.Current.MainWindow) == true ? dialog.FileName : null;
    }

    public void ShowError(string message) =>
        MessageBox.Show(Application.Current.MainWindow, message, "Fehler",
            MessageBoxButton.OK, MessageBoxImage.Error);

    /// <summary>Kopiert in die Zwischenablage und leert sie nach 30 Sekunden wieder.</summary>
    public void CopyToClipboard(string text)
    {
        try
        {
            Clipboard.SetText(text);
        }
        catch (COMException)
        {
            ShowError("Die Zwischenablage ist gerade von einem anderen Programm belegt. Bitte nochmal versuchen.");
            return;
        }

        _clipboardTimer?.Stop();
        _clipboardTimer = new DispatcherTimer { Interval = ClipboardLifetime };
        _clipboardTimer.Tick += (_, _) =>
        {
            _clipboardTimer.Stop();
            try
            {
                if (Clipboard.ContainsText() && Clipboard.GetText() == text) Clipboard.Clear();
            }
            catch (COMException) { /* dann eben nicht */ }
        };
        _clipboardTimer.Start();
        Notify?.Invoke($"In die Zwischenablage kopiert – wird nach {ClipboardLifetime.TotalSeconds:0} Sekunden geleert.");
    }
}
