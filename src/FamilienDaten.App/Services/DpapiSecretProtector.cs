using System.Security.Cryptography;
using System.Text;
using FamilienDaten.Core.Storage;

namespace FamilienDaten.App.Services;

/// <summary>
/// Verschlüsselt mit der Windows Data Protection API, gebunden an den angemeldeten Windows-Benutzer.
/// Die Datei ist damit nur von diesem Benutzer auf diesem PC lesbar.
/// </summary>
public sealed class DpapiSecretProtector : ISecretProtector
{
    private static readonly byte[] Entropy = "FamilienDaten.v1"u8.ToArray();

    public string Protect(string plainText) =>
        Convert.ToBase64String(ProtectedData.Protect(
            Encoding.UTF8.GetBytes(plainText), Entropy, DataProtectionScope.CurrentUser));

    public string Unprotect(string protectedText) =>
        Encoding.UTF8.GetString(ProtectedData.Unprotect(
            Convert.FromBase64String(protectedText), Entropy, DataProtectionScope.CurrentUser));
}
