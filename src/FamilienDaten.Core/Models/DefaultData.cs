namespace FamilienDaten.Core.Models;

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
