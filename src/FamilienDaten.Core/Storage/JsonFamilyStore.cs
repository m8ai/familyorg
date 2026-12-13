using System.Text.Encodings.Web;
using System.Text.Json;
using FamilienDaten.Core.Models;

namespace FamilienDaten.Core.Storage;

/// <summary>Ver- und Entschlüsselt Passwörter für die Ablage in der Datei.</summary>
public interface ISecretProtector
{
    string Protect(string plainText);
    string Unprotect(string protectedText);
}

/// <summary>Liest und schreibt die Daten als JSON-Datei. Passwörter werden verschlüsselt abgelegt.</summary>
public sealed class JsonFamilyStore(string dataDirectory, ISecretProtector protector)
{
    public const string FileName = "daten.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        // Umlaute lesbar in die Datei schreiben (statt ä); die Datei wird nie in HTML eingebettet.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    /// Je Zelle (Bereich, Person) der zuletzt gespeicherte Klartext und sein verschlüsselter Wert.
    /// Verschlüsseln kostet ~0,4 ms je Passwort; so wird beim automatischen Speichern nur ein
    /// geändertes Passwort neu verschlüsselt. Der Schlüssel ist bewusst die Zelle und nicht der Klartext:
    /// gleiche Passwörter in verschiedenen Zellen bekommen weiterhin verschiedene verschlüsselte Werte.
    /// </summary>
    private Dictionary<(Guid Area, Guid Member), (string Plain, string Protected)> _protectedCache = [];

    public string DataDirectory { get; } = dataDirectory;
    public string FilePath => Path.Combine(DataDirectory, FileName);
    public string BackupPath => FilePath + ".bak";
    public string AvatarDirectory => Path.Combine(DataDirectory, "avatare");

    /// <summary>Lädt die Daten; existiert noch keine Datei, werden Startdaten geliefert.</summary>
    public FamilyData Load()
    {
        if (!File.Exists(FilePath))
            return DefaultData.Create();

        var data = JsonSerializer.Deserialize<FamilyData>(File.ReadAllText(FilePath), Options)
                   ?? throw new InvalidDataException($"Die Datei {FilePath} ist leer oder ungültig.");

        var cache = new Dictionary<(Guid, Guid), (string, string)>();
        foreach (var (area, memberId, entry) in data.Areas.SelectMany(a => a.Entries.Select(kv => (a, kv.Key, kv.Value))))
        {
            if (entry.Password.Length == 0) continue;
            try
            {
                var protectedValue = entry.Password;
                entry.Password = protector.Unprotect(protectedValue);
                cache[(area.Id, memberId)] = (entry.Password, protectedValue);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(
                    "Ein Passwort konnte nicht entschlüsselt werden. Die Daten wurden vermutlich " +
                    "unter einem anderen Windows-Benutzer oder auf einem anderen PC gespeichert.", ex);
            }
        }
        _protectedCache = cache;
        return data;
    }

    /// <summary>Speichert atomar (erst temporäre Datei, dann ersetzen) und behält eine .bak-Kopie.</summary>
    public void Save(FamilyData data)
    {
        Directory.CreateDirectory(DataDirectory);

        var oldCache = _protectedCache;
        var newCache = new Dictionary<(Guid, Guid), (string, string)>();
        string Protect(Guid areaId, Guid memberId, string plain)
        {
            if (plain.Length == 0) return "";
            var key = (areaId, memberId);
            var value = oldCache.TryGetValue(key, out var cached) && cached.Plain == plain
                ? cached.Protected
                : protector.Protect(plain);
            newCache[key] = (plain, value);
            return value;
        }

        var toWrite = new FamilyData
        {
            Version = data.Version,
            Members = [.. data.Members.Select(m => new Member { Id = m.Id, Name = m.Name, AvatarFile = m.AvatarFile })],
            Areas = [.. data.Areas.Select(a => new Area
            {
                Id = a.Id,
                Name = a.Name,
                Entries = a.Entries
                    .Where(kv => !kv.Value.IsEmpty)
                    .ToDictionary(kv => kv.Key, kv => new Entry
                    {
                        Login = kv.Value.Login,
                        Password = Protect(a.Id, kv.Key, kv.Value.Password),
                        Notes = kv.Value.Notes,
                    }),
            })],
        };

        var tempPath = FilePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(toWrite, Options));

        if (File.Exists(FilePath))
            File.Replace(tempPath, FilePath, BackupPath);
        else
            File.Move(tempPath, FilePath);

        // Erst nach erfolgreichem Schreiben übernehmen; entfernte Passwörter fallen dabei heraus
        _protectedCache = newCache;
    }

    /// <summary>
    /// Kopiert Daten einmalig von einem alten Ort, falls am neuen Ort noch keine Datei liegt.
    /// Der alte Ort bleibt unverändert. Liefert true, wenn etwas übernommen wurde.
    /// </summary>
    public static bool MigrateFrom(string oldDirectory, string newDirectory)
    {
        var oldFile = Path.Combine(oldDirectory, FileName);
        var newFile = Path.Combine(newDirectory, FileName);
        if (File.Exists(newFile) || !File.Exists(oldFile)) return false;
        if (Path.GetFullPath(oldDirectory).Equals(Path.GetFullPath(newDirectory), StringComparison.OrdinalIgnoreCase)) return false;

        Directory.CreateDirectory(newDirectory);
        var oldAvatars = Path.Combine(oldDirectory, "avatare");
        if (Directory.Exists(oldAvatars))
        {
            var newAvatars = Path.Combine(newDirectory, "avatare");
            Directory.CreateDirectory(newAvatars);
            foreach (var file in Directory.GetFiles(oldAvatars))
                File.Copy(file, Path.Combine(newAvatars, Path.GetFileName(file)), overwrite: true);
        }
        // Datendatei zuletzt kopieren: existiert sie, ist die Übernahme vollständig
        File.Copy(oldFile, newFile);
        return true;
    }

    /// <summary>Kopiert ein Bild in den Avatar-Ordner und liefert den neuen Dateinamen.</summary>
    public string ImportAvatar(Guid memberId, string sourcePath)
    {
        Directory.CreateDirectory(AvatarDirectory);
        var fileName = $"{memberId:N}_{DateTime.UtcNow.Ticks}{Path.GetExtension(sourcePath).ToLowerInvariant()}";
        File.Copy(sourcePath, Path.Combine(AvatarDirectory, fileName));
        return fileName;
    }

    public void DeleteAvatar(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return;
        var path = Path.Combine(AvatarDirectory, Path.GetFileName(fileName));
        try { File.Delete(path); } catch (IOException) { /* Bild evtl. noch in Benutzung – egal */ }
    }

    public string? GetAvatarPath(string? fileName) =>
        string.IsNullOrEmpty(fileName) ? null : Path.Combine(AvatarDirectory, Path.GetFileName(fileName));
}
