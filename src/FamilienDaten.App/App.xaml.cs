using System.IO;
using System.Windows;
using FamilienDaten.App.Services;
using FamilienDaten.Core.Models;
using FamilienDaten.Core.Storage;
using FamilienDaten.Core.ViewModels;

namespace FamilienDaten.App;

public partial class App : Application
{
    /// <summary>Daten liegen im selben Ordner wie die EXE.</summary>
    public static string DataDirectory { get; } =
        Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;

    /// <summary>Früherer Speicherort (erste Version); wird einmalig übernommen.</summary>
    private static readonly string LegacyDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FamilienDaten");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Resources.Add("InverseBoolToVis", new InverseBoolToVisibilityConverter());
        Resources.Add("PathToImage", new PathToImageConverter());

        var store = new JsonFamilyStore(DataDirectory, new DpapiSecretProtector());
        string? migrated = null;
        try
        {
            migrated = JsonFamilyStore.MigrateFrom(LegacyDirectory, DataDirectory) ? LegacyDirectory : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                $"Die bisherigen Daten aus\n{LegacyDirectory}\nkonnten nicht in den Ordner der App kopiert werden:\n{ex.Message}\n\n" +
                "Liegt die EXE in einem Ordner ohne Schreibrechte (z. B. „Programme“)? Dann bitte an einen anderen Ort verschieben.",
                "Familien-Daten", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        FamilyData data;
        try
        {
            data = store.Load();
        }
        catch (Exception ex)
        {
            // Bewusst NICHT mit Startdaten weitermachen: das würde die vorhandene Datei überschreiben.
            MessageBox.Show(
                $"Die Daten konnten nicht geladen werden.\n\n{ex.Message}\n\nDatei: {store.FilePath}\n\n" +
                "Die Datei wurde nicht verändert. Eine ältere Fassung liegt ggf. als daten.json.bak daneben.",
                "Familien-Daten", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        var ui = new WpfUserInteraction();
        var viewModel = new MainViewModel(data, store, ui);
        ui.Notify += message => viewModel.StatusText = message;

        MainWindow = new MainWindow(viewModel, store);
        if (migrated is not null)
            viewModel.StatusText = $"Daten aus {migrated} übernommen (dort nicht gelöscht).";
        MainWindow.Show();
    }
}
