using Traktor4Tsi.Core;
using Traktor4Tsi.Core.Format;

namespace Traktor4Tsi.Tests;

public class MappingGeneratorTests
{
    private static string FixturePath([System.Runtime.CompilerServices.CallerFilePath] string here = "")
        => Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "sample_master_mapping.tsi");

    private static string CatalogPath([System.Runtime.CompilerServices.CallerFilePath] string here = "")
        => Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "data", "traktor_commands_catalog_v4.5.1.json");

    private static Device LoadTemplate()
        => TsiDocument.LoadFile(FixturePath()).Mappings.Devices.List.First();

    [Fact]
    public void GenerateFullMapping_OneInstancePerCommand_AllTargetDeckA()
    {
        var catalog = CommandCatalog.LoadFile(Path.GetFullPath(CatalogPath()));
        var device = MappingGenerator.GenerateFullMapping(LoadTemplate(), catalog, "test");

        int expected = catalog.Commands.Count(c => c.HasIn) + catalog.Commands.Count(c => c.HasOut);
        Assert.Equal(expected, device.Data.Mappings.List.Mappings.Count);
        Assert.All(device.Data.Mappings.List.Mappings,
            m => Assert.Equal(MappingTargetDeck.AorFx1orRemixDeck1Slot1OrGlobal, m.Settings.Deck));
    }

    [Fact]
    public void GenerateQuadMapping_DeckAndFxUnitCommandsGetFourInstances_OthersGetOne()
    {
        var catalog = CommandCatalog.LoadFile(Path.GetFullPath(CatalogPath()));
        var device = MappingGenerator.GenerateQuadMapping(LoadTemplate(), catalog, "test");

        var byControlId = device.Data.Mappings.List.Mappings
            .GroupBy(m => m.TraktorControlId)
            .ToDictionary(g => g.Key, g => g.Select(m => m.Settings.Deck).Distinct().Count());

        foreach (var command in catalog.Commands)
        {
            int distinctDecks = byControlId[command.Id];
            if (command.Target is "deck" or "FX unit")
                Assert.Equal(4, distinctDecks);
            else
                Assert.Equal(1, distinctDecks);
        }

        // Slot 1 (Deck A / FX Unit 1 / Global) must keep the exact same CC
        // layout generate-full-mapping would produce, so an already
        // imported master mapping's bindings don't move.
        var fullMapping = MappingGenerator.GenerateFullMapping(LoadTemplate(), catalog, "test");
        var fullMidiByBindingId = fullMapping.Data.Mappings.MidiBindings.Bindings
            .ToDictionary(b => b.BindingId, b => b.MidiNote);
        var fullMappingsByControlAndType = fullMapping.Data.Mappings.List.Mappings
            .ToDictionary(m => (m.TraktorControlId, m.Type), m => fullMidiByBindingId[m.MidiNoteBindingId]);

        var quadMidiByBindingId = device.Data.Mappings.MidiBindings.Bindings
            .ToDictionary(b => b.BindingId, b => b.MidiNote);
        var slot1Mappings = device.Data.Mappings.List.Mappings
            .Where(m => m.Settings.Deck == MappingTargetDeck.AorFx1orRemixDeck1Slot1OrGlobal);

        foreach (var m in slot1Mappings)
        {
            string quadNote = quadMidiByBindingId[m.MidiNoteBindingId];
            string fullNote = fullMappingsByControlAndType[(m.TraktorControlId, m.Type)];
            Assert.Equal(fullNote, quadNote);
        }
    }
}
