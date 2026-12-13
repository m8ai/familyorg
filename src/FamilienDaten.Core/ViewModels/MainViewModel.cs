using System.Collections.ObjectModel;
using FamilienDaten.Core.Models;
using FamilienDaten.Core.Storage;

namespace FamilienDaten.Core.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly JsonFamilyStore _store;
    private readonly IUserInteraction _ui;
    private readonly int _version;
    private string _newAreaName = "";
    private string _statusText = "";

    public MainViewModel(FamilyData data, JsonFamilyStore store, IUserInteraction ui)
    {
        _store = store;
        _ui = ui;
        _version = data.Version;

        Members = new(data.Members.Select((m, i) => new MemberViewModel(m, i, store, RaiseChanged)));
        Areas = new(data.Areas.Select(a => new AreaViewModel(a, Members, RaiseChanged, ui)));
        UpdatePositions();

        AddAreaCommand = new RelayCommand(() => AddArea());
        RemoveAreaCommand = new RelayCommand(p => { if (p is AreaViewModel a) RemoveArea(a); });
        MoveAreaUpCommand = new RelayCommand(p => { if (p is AreaViewModel a) MoveArea(a, -1); });
        MoveAreaDownCommand = new RelayCommand(p => { if (p is AreaViewModel a) MoveArea(a, +1); });
        ChangeAvatarCommand = new RelayCommand(p => { if (p is MemberViewModel m) ChangeAvatar(m); });
        RemoveAvatarCommand = new RelayCommand(p => { if (p is MemberViewModel m) RemoveAvatar(m); });
    }

    /// <summary>Wird bei jeder zu speichernden Änderung ausgelöst.</summary>
    public event EventHandler? DataChanged;

    public ObservableCollection<MemberViewModel> Members { get; }
    public ObservableCollection<AreaViewModel> Areas { get; }

    public string NewAreaName { get => _newAreaName; set => SetProperty(ref _newAreaName, value); }
    public string StatusText { get => _statusText; set => SetProperty(ref _statusText, value); }

    public RelayCommand AddAreaCommand { get; }
    public RelayCommand RemoveAreaCommand { get; }
    public RelayCommand MoveAreaUpCommand { get; }
    public RelayCommand MoveAreaDownCommand { get; }
    public RelayCommand ChangeAvatarCommand { get; }
    public RelayCommand RemoveAvatarCommand { get; }

    public AreaViewModel AddArea()
    {
        var name = string.IsNullOrWhiteSpace(NewAreaName) ? "Neuer Bereich" : NewAreaName.Trim();
        var area = new AreaViewModel(new Area { Name = name }, Members, RaiseChanged, _ui)
        {
            // Ohne eingegebenen Namen gleich zum Umbenennen öffnen
            IsEditingName = string.IsNullOrWhiteSpace(NewAreaName),
        };
        Areas.Add(area);
        NewAreaName = "";
        UpdatePositions();
        RaiseChanged();
        return area;
    }

    public bool RemoveArea(AreaViewModel area)
    {
        var hasData = area.Entries.Any(e => !e.ToModel().IsEmpty);
        var question = hasData
            ? $"Bereich „{area.Name}“ mit allen eingetragenen Werten löschen?"
            : $"Bereich „{area.Name}“ löschen?";
        if (!_ui.Confirm(question, "Bereich löschen")) return false;

        Areas.Remove(area);
        UpdatePositions();
        RaiseChanged();
        return true;
    }

    public void MoveArea(AreaViewModel area, int delta)
    {
        var from = Areas.IndexOf(area);
        var to = from + delta;
        if (from < 0 || to < 0 || to >= Areas.Count) return;
        Areas.Move(from, to);
        UpdatePositions();
        RaiseChanged();
    }

    private void ChangeAvatar(MemberViewModel member)
    {
        var source = _ui.PickImageFile();
        if (source is null) return;
        try
        {
            var old = member.AvatarFile;
            member.AvatarFile = _store.ImportAvatar(member.Id, source);
            _store.DeleteAvatar(old);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _ui.ShowError($"Das Bild konnte nicht übernommen werden:\n{ex.Message}");
        }
    }

    private void RemoveAvatar(MemberViewModel member)
    {
        var old = member.AvatarFile;
        member.AvatarFile = null;
        _store.DeleteAvatar(old);
    }

    private void UpdatePositions()
    {
        for (var i = 0; i < Areas.Count; i++)
        {
            Areas[i].CanMoveUp = i > 0;
            Areas[i].CanMoveDown = i < Areas.Count - 1;
        }
    }

    private void RaiseChanged() => DataChanged?.Invoke(this, EventArgs.Empty);

    public FamilyData ToModel() => new()
    {
        Version = _version,
        Members = [.. Members.Select(m => m.ToModel())],
        Areas = [.. Areas.Select(a => a.ToModel())],
    };
}
