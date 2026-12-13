using FamilienDaten.Core.Models;
using FamilienDaten.Core.Storage;

namespace FamilienDaten.Core.ViewModels;

public sealed class MemberViewModel : ObservableObject
{
    private static readonly string[] Palette = ["#4F7CAC", "#C0587E", "#3A9D7A", "#D98E32", "#7A5FB0", "#5A8F3D"];

    private readonly JsonFamilyStore _store;
    private readonly Action _changed;
    private string _name;
    private string? _avatarFile;

    public MemberViewModel(Member model, int index, JsonFamilyStore store, Action changed)
    {
        Id = model.Id;
        _name = model.Name;
        _avatarFile = model.AvatarFile;
        _store = store;
        _changed = changed;
        ColorHex = Palette[index % Palette.Length];
    }

    public Guid Id { get; }
    public string ColorHex { get; }

    public string Name
    {
        get => _name;
        set
        {
            if (!SetProperty(ref _name, value)) return;
            OnPropertyChanged(nameof(Initial));
            _changed();
        }
    }

    public string Initial => string.IsNullOrWhiteSpace(Name) ? "?" : Name.Trim()[..1].ToUpperInvariant();

    public string? AvatarFile
    {
        get => _avatarFile;
        set
        {
            if (!SetProperty(ref _avatarFile, value)) return;
            OnPropertyChanged(nameof(AvatarPath));
            OnPropertyChanged(nameof(HasAvatar));
            _changed();
        }
    }

    public string? AvatarPath => _store.GetAvatarPath(AvatarFile) is { } p && File.Exists(p) ? p : null;
    public bool HasAvatar => AvatarPath is not null;

    public Member ToModel() => new() { Id = Id, Name = Name, AvatarFile = AvatarFile };
}
