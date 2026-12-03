using Traktor4Tsi.Core;

namespace Traktor4Tsi.Tests;

public class RoundTripTests
{
    private static string FixturePath([System.Runtime.CompilerServices.CallerFilePath] string here = "")
        => Path.Combine(Path.GetDirectoryName(here)!, "Fixtures", "sample_master_mapping.tsi");

    [Fact]
    public void RoundTrip_IsByteIdentical()
    {
        string original = File.ReadAllText(FixturePath());
        var doc = TsiDocument.Load(original);
        string reEncoded = doc.ToXml();

        Assert.Equal(original, reEncoded);
    }

    [Fact]
    public void Load_ParsesExpectedMappingCount()
    {
        var doc = TsiDocument.LoadFile(FixturePath());
        var device = Assert.Single(doc.Mappings.Devices.List);

        // This fixture is our own generated master mapping (data/traktor_commands_catalog_v4.5.1.json
        // has 524 commands: 417 In + 460 Out = 877 total mapping slots).
        Assert.Equal(877, device.Data.Mappings.List.Mappings.Count);
        Assert.Equal(877, device.Data.Mappings.MidiBindings.Bindings.Count);
    }

    [Fact]
    public void Load_ThenSaveToNewPath_AlsoRoundTrips()
    {
        string tempPath = Path.GetTempFileName();
        try
        {
            var doc = TsiDocument.LoadFile(FixturePath());
            doc.Save(tempPath);

            // Loading what we just saved should parse cleanly and re-save identically.
            var reloaded = TsiDocument.LoadFile(tempPath);
            Assert.Equal(doc.ToXml(), reloaded.ToXml());
        }
        finally
        {
            File.Delete(tempPath);
        }
    }
}

public class CommandCatalogTests
{
    private static string CatalogPath([System.Runtime.CompilerServices.CallerFilePath] string here = "")
        => Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "data", "traktor_commands_catalog_v4.5.1.json");

    [Fact]
    public void LoadFile_ParsesExpectedCommandCount()
    {
        var catalog = CommandCatalog.LoadFile(Path.GetFullPath(CatalogPath()));

        Assert.Equal("Pro 4.5.1", catalog.TraktorVersion);
        Assert.Equal(524, catalog.Commands.Count);
        Assert.Equal(417, catalog.Commands.Count(c => c.HasIn));
        Assert.Equal(460, catalog.Commands.Count(c => c.HasOut));
    }
}
