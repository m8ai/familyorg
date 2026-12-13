using System.Text.Json.Serialization;

namespace FamilienDaten.Core.Models;

/// <summary>Gesamter gespeicherter Datenbestand.</summary>
public sealed class FamilyData
{
    public int Version { get; set; } = 1;
    public List<Member> Members { get; set; } = [];
    public List<Area> Areas { get; set; } = [];
}

public sealed class Member
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";

    /// <summary>Dateiname des Avatars im Avatar-Ordner, oder null.</summary>
    public string? AvatarFile { get; set; }
}

/// <summary>Ein Bereich (eine Zeile), z. B. "E-Mail" oder "Bank".</summary>
public sealed class Area
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";

    /// <summary>Einträge je Familienmitglied (Schlüssel = Member.Id).</summary>
    public Dictionary<Guid, Entry> Entries { get; set; } = [];
}

public sealed class Entry
{
    public string Login { get; set; } = "";

    /// <summary>Im Speicher Klartext, in der Datei verschlüsselt.</summary>
    public string Password { get; set; } = "";

    public string Notes { get; set; } = "";

    [JsonIgnore]
    public bool IsEmpty =>
        Login.Length == 0 && Password.Length == 0 && Notes.Length == 0;
}

/// <summary>Startdaten beim allerersten Start.</summary>
public static class DefaultData
{
    public static readonly string[] MemberNames = ["Alexander", "Tatjana", "Maximilian", "Emilia"];
    public static readonly string[] AreaNames = ["E-Mail", "Bank", "Krankenkasse", "Streaming"];

    public static FamilyData Create() => new()
    {
        Members = [.. MemberNames.Select(n => new Member { Name = n })],
        Areas = [.. AreaNames.Select(n => new Area { Name = n })],
    };
}
