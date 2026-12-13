using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using FamilienDaten.Core.Storage;
using FamilienDaten.Core.ViewModels;

namespace FamilienDaten.App;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly JsonFamilyStore _store;
    private readonly DispatcherTimer _saveTimer;
    private bool _hasPendingChanges;

    public MainWindow(MainViewModel viewModel, JsonFamilyStore store)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _store = store;
        DataContext = viewModel;

        ScrollBarSpacer.Width = new GridLength(SystemParameters.VerticalScrollBarWidth);
        PathText.Text = $"Daten: {store.FilePath}";
        PathText.ToolTip = store.FilePath;
        viewModel.StatusText = File.Exists(store.FilePath) ? "Daten geladen." : "Neu angelegt – Änderungen werden automatisch gespeichert.";

        // Automatisch speichern, kurz nachdem nicht mehr getippt wird
        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        _saveTimer.Tick += (_, _) => Save();
        viewModel.DataChanged += (_, _) =>
        {
            _hasPendingChanges = true;
            _saveTimer.Stop();
            _saveTimer.Start();
        };

        // Neuen Bereich ins Bild holen
        viewModel.Areas.CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Add)
                Dispatcher.BeginInvoke(
                    () => (AreaList.Template.FindName("PART_Scroller", AreaList) as ScrollViewer)?.ScrollToEnd(),
                    DispatcherPriority.Background);
        };
    }

    // --- Bereichsname per Doppelklick umbenennen ---

    private void AreaName_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && sender is FrameworkElement { DataContext: AreaViewModel area })
        {
            area.IsEditingName = true;
            e.Handled = true;
        }
    }

    private void AreaNameBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && sender is TextBox box)
        {
            Dispatcher.BeginInvoke(() => { box.Focus(); box.SelectAll(); }, DispatcherPriority.Input);
        }
    }

    private void AreaNameBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: AreaViewModel area }) area.EndEditName();
    }

    private void AreaNameBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Escape && sender is FrameworkElement { DataContext: AreaViewModel area })
        {
            area.EndEditName();
            e.Handled = true;
        }
    }

    private bool Save()
    {
        _saveTimer.Stop();
        if (!_hasPendingChanges) return true;
        try
        {
            _store.Save(_viewModel.ToModel());
            _hasPendingChanges = false;
            _viewModel.StatusText = $"Gespeichert um {DateTime.Now:HH:mm:ss}";
            return true;
        }
        catch (Exception ex)
        {
            _viewModel.StatusText = $"Speichern fehlgeschlagen: {ex.Message}";
            return false;
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!Save())
        {
            var answer = MessageBox.Show(this,
                $"Die letzten Änderungen konnten nicht gespeichert werden:\n{_viewModel.StatusText}\n\nTrotzdem beenden?",
                "Familien-Daten", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
            e.Cancel = answer != MessageBoxResult.Yes;
        }
        base.OnClosing(e);
    }
}
