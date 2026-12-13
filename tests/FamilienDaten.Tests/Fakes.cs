using System.Text;
using FamilienDaten.Core.Storage;
using FamilienDaten.Core.ViewModels;

namespace FamilienDaten.Tests;

/// <summary>Umkehrbare Pseudo-Verschlüsselung, damit Tests ohne DPAPI laufen.</summary>
internal sealed class FakeProtector : ISecretProtector
{
    private const string Prefix = "ENC:";
    private int _salt;

    public int ProtectCalls { get; private set; }

    /// <summary>Wie DPAPI: jeder Aufruf liefert einen anderen Wert, auch für denselben Klartext.</summary>
    public string Protect(string plainText)
    {
        ProtectCalls++;
        return Prefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(plainText)) + "#" + _salt++;
    }

    public string Unprotect(string protectedText) =>
        protectedText.StartsWith(Prefix, StringComparison.Ordinal)
            ? Encoding.UTF8.GetString(Convert.FromBase64String(protectedText[Prefix.Length..protectedText.LastIndexOf('#')]))
            : throw new FormatException("nicht verschlüsselt");
}

internal sealed class FakeUi : IUserInteraction
{
    public bool ConfirmResult { get; set; } = true;
    public int ConfirmCount { get; private set; }
    public List<string> Copied { get; } = [];
    public string? ImageToPick { get; set; }

    public bool Confirm(string message, string title) { ConfirmCount++; return ConfirmResult; }
    public string? PickImageFile() => ImageToPick;
    public void CopyToClipboard(string text) => Copied.Add(text);
    public void ShowError(string message) => throw new AssertFailedException(message);
}

internal sealed class TempDir : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FamilienDatenTests", Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true); }
}
