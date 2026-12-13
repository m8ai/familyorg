namespace FamilienDaten.Core.Storage;

/// <summary>Ver- und Entschlüsselt Passwörter für die Ablage in der Datei.</summary>
public interface ISecretProtector
{
    string Protect(string plainText);
    string Unprotect(string protectedText);
}
