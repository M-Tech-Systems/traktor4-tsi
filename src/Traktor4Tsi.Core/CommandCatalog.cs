using System.Text.Json;
using System.Text.Json.Serialization;

namespace Traktor4Tsi.Core;

/// <summary>
/// One row from the Traktor Pro 4.5.1 command catalog (every command the
/// real Controller Manager offers, with the id a .tsi file carries for it).
/// Source: Interaktiv Audio, interaktivaudio.com/traktor-commands, CC BY 4.0,
/// read by hand against real Traktor -- not decompiled, not guessed.
/// </summary>
public sealed record CatalogCommand
{
    [JsonPropertyName("name")] public required string Name { get; init; }
    [JsonPropertyName("section")] public required string Section { get; init; }
    [JsonPropertyName("direction")] public required string Direction { get; init; } // "in" | "out" | "both"
    [JsonPropertyName("kind")] public required string Kind { get; init; }
    [JsonPropertyName("target")] public string? Target { get; init; }
    [JsonPropertyName("id")] public required int Id { get; init; }
    [JsonPropertyName("pro4Only")] public bool Pro4Only { get; init; }

    public bool HasIn => Direction is "in" or "both";
    public bool HasOut => Direction is "out" or "both";
}

public sealed class CommandCatalog
{
    public required string TraktorVersion { get; init; }
    public required IReadOnlyList<CatalogCommand> Commands { get; init; }

    public static CommandCatalog LoadFile(string path)
    {
        using var stream = File.OpenRead(path);
        var doc = JsonSerializer.Deserialize<CatalogJson>(stream)
            ?? throw new InvalidDataException("Could not parse command catalog JSON.");

        return new CommandCatalog
        {
            TraktorVersion = doc.Traktor,
            Commands = doc.Commands,
        };
    }

    private sealed record CatalogJson(
        [property: JsonPropertyName("traktor")] string Traktor,
        [property: JsonPropertyName("commands")] List<CatalogCommand> Commands);
}
