using System.Collections.ObjectModel;
using FamilienDaten.Core.Models;

namespace FamilienDaten.Core.ViewModels;

/// <summary>Eine Zeile: ein Bereich mit je einer Zelle pro Familienmitglied.</summary>
public sealed class AreaViewModel : ObservableObject
{
    private readonly Action _changed;
    private string _name;
    private bool _isEditingName;
    private bool _canMoveUp;
    private bool _canMoveDown;

    public AreaViewModel(Area model, IEnumerable<MemberViewModel> members, Action changed, IUserInteraction ui)
    {
        Id = model.Id;
        _name = model.Name;
        _changed = changed;
        Entries = new(members.Select(m =>
            new EntryViewModel(model.Entries.GetValueOrDefault(m.Id) ?? new Entry(), m, changed, ui)));
    }

    public Guid Id { get; }
    public ObservableCollection<EntryViewModel> Entries { get; }

    public string Name { get => _name; set { if (SetProperty(ref _name, value)) _changed(); } }

    /// <summary>Nur Anzeige: Name wird gerade bearbeitet (Doppelklick).</summary>
    public bool IsEditingName { get => _isEditingName; set => SetProperty(ref _isEditingName, value); }

    /// <summary>Beendet das Umbenennen; ein leerer Name wird nicht übernommen.</summary>
    public void EndEditName()
    {
        if (string.IsNullOrWhiteSpace(Name)) Name = "Unbenannt";
        else if (Name != Name.Trim()) Name = Name.Trim();
        IsEditingName = false;
    }

    public bool CanMoveUp { get => _canMoveUp; set => SetProperty(ref _canMoveUp, value); }
    public bool CanMoveDown { get => _canMoveDown; set => SetProperty(ref _canMoveDown, value); }

    public Area ToModel() => new()
    {
        Id = Id,
        Name = Name,
        Entries = Entries.ToDictionary(e => e.Member.Id, e => e.ToModel()),
    };
}
