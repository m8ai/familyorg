using FamilienDaten.Core.Models;

namespace FamilienDaten.Core.ViewModels;

/// <summary>Eine Zelle: Werte eines Familienmitglieds in einem Bereich.</summary>
public sealed class EntryViewModel : ObservableObject
{
    private readonly Action _changed;
    private string _login;
    private string _password;
    private string _notes;
    private bool _isPasswordVisible;

    public EntryViewModel(Entry model, MemberViewModel member, Action changed, IUserInteraction ui)
    {
        Member = member;
        _login = model.Login;
        _password = model.Password;
        _notes = model.Notes;
        _changed = changed;

        TogglePasswordCommand = new RelayCommand(() => IsPasswordVisible = !IsPasswordVisible);
        CopyLoginCommand = new RelayCommand(() => { if (Login.Length > 0) ui.CopyToClipboard(Login); });
        CopyPasswordCommand = new RelayCommand(() => { if (Password.Length > 0) ui.CopyToClipboard(Password); });
    }

    public MemberViewModel Member { get; }

    public string Login { get => _login; set { if (SetProperty(ref _login, value)) _changed(); } }
    /// <summary>
    /// Notiz aus früheren Versionen: wird in der Oberfläche nicht mehr angezeigt,
    /// aber unverändert mitgespeichert, damit nichts verloren geht.
    /// </summary>
    public string Notes => _notes;

    public string Password
    {
        get => _password;
        set
        {
            if (!SetProperty(ref _password, value)) return;
            OnPropertyChanged(nameof(MaskedPassword));
            _changed();
        }
    }

    public string MaskedPassword => Password.Length == 0 ? "" : "••••••••";

    /// <summary>Nur Anzeige, wird nicht gespeichert.</summary>
    public bool IsPasswordVisible { get => _isPasswordVisible; set => SetProperty(ref _isPasswordVisible, value); }

    public RelayCommand TogglePasswordCommand { get; }
    public RelayCommand CopyLoginCommand { get; }
    public RelayCommand CopyPasswordCommand { get; }

    public Entry ToModel() => new() { Login = Login, Password = Password, Notes = Notes };
}
