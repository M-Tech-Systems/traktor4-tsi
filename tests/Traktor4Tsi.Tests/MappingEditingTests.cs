using Traktor4Tsi.Core;
using Traktor4Tsi.Core.Format;

namespace Traktor4Tsi.Tests;

/// <summary>
/// Exercises the same hand-add-a-mapping logic the GUI's Mapping Editor tab
/// uses (MainWindow.Editor.cs's OnUpsertMapping), directly against the Core
/// APIs -- since the GUI itself can only be eyeballed by a human, this is
/// the automated proof that constructing a brand-new Mapping/MidiNoteBinding
/// and adding it to a real device still produces a valid, round-trippable file.
/// </summary>
public class MappingEditingTests
{
    private static string FixturePath([System.Runtime.CompilerServices.CallerFilePath] string here = "")
        => Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "sample_master_mapping.tsi");

    [Fact]
    public void AddingANewHandBuiltMapping_SavesAndRoundTrips()
    {
        var doc = TsiDocument.LoadFile(FixturePath());
        var device = Assert.Single(doc.Mappings.Devices.List);

        int originalCount = device.Data.Mappings.List.Mappings.Count;

        // Channel 8 is guaranteed unused by this fixture's generator (which only
        // used channels 1-7 for its 877 sequential slots), so this is a clean add.
        const string midiNote = "Ch08.CC.050";
        Assert.Contains(device.Data.MidiDefinitions.In.Definitions, d => d.MidiNote == midiNote);
        Assert.DoesNotContain(device.Data.Mappings.MidiBindings.Bindings, b => b.MidiNote == midiNote);

        string settingsFrameId = device.Data.Mappings.List.Mappings[0].Settings.FrameId;
        string bindingFrameId = device.Data.Mappings.MidiBindings.Bindings[0].FrameId;
        string mappingFrameId = device.Data.Mappings.List.Mappings[0].FrameId;

        var settings = new MappingSettings(
            settingsFrameId,
            MappingControllerType.Button,
            MappingInteractionMode.Trigger,
            MappingTargetDeck.AorFx1orRemixDeck1Slot1OrGlobal,
            comment: "hand-built test mapping");

        int newBindingId = device.Data.Mappings.MidiBindings.Bindings.Max(b => b.BindingId) + 2;
        var binding = new MidiNoteBinding(bindingFrameId, newBindingId, midiNote);
        var mapping = new Mapping(mappingFrameId, newBindingId, MappingType.In, traktorControlId: 100, settings);

        device.Data.Mappings.MidiBindings.Bindings.Add(binding);
        device.Data.Mappings.List.Mappings.Add(mapping);

        Assert.Equal(originalCount + 1, device.Data.Mappings.List.Mappings.Count);

        string tempPath = Path.GetTempFileName();
        try
        {
            doc.Save(tempPath);

            // Round-trip proof: what we just hand-built decodes and re-encodes identically.
            string saved = File.ReadAllText(tempPath);
            var reloaded = TsiDocument.Load(saved);
            Assert.Equal(saved, reloaded.ToXml());

            var reloadedDevice = Assert.Single(reloaded.Mappings.Devices.List);
            Assert.Equal(originalCount + 1, reloadedDevice.Data.Mappings.List.Mappings.Count);
            var reloadedMapping = reloadedDevice.Data.Mappings.List.Mappings.Single(m => m.TraktorControlId == 100 && m.Settings.Comment == "hand-built test mapping");
            var reloadedBinding = reloadedDevice.Data.Mappings.MidiBindings.Bindings.Single(b => b.BindingId == reloadedMapping.MidiNoteBindingId);
            Assert.Equal(midiNote, reloadedBinding.MidiNote);
        }
        finally
        {
            File.Delete(tempPath);
        }
    }
}
