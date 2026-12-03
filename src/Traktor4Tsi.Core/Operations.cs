using System.Text;

namespace Traktor4Tsi.Core;

/// <summary>
/// The four real operations this library supports, each returning a plain
/// text report plus a success flag. Both the CLI and the GUI call these
/// directly -- neither re-implements the logic, so they can't drift apart.
/// </summary>
public static class Operations
{
    public sealed record Result(bool Success, string Report);

    public static Result RoundtripCheck(string path)
    {
        var sb = new StringBuilder();
        string originalXml = File.ReadAllText(path);
        TsiDocument doc;
        try
        {
            doc = TsiDocument.Load(originalXml);
        }
        catch (Exception ex)
        {
            sb.AppendLine($"FAILED to parse: {ex.GetType().Name}: {ex.Message}");
            return new Result(false, sb.ToString());
        }

        string roundTripped = doc.ToXml();
        if (roundTripped == originalXml)
        {
            sb.AppendLine($"ROUND-TRIP OK: {path}");
            sb.AppendLine($"  {originalXml.Length:N0} bytes, byte-identical after decode+re-encode.");
            return new Result(true, sb.ToString());
        }

        sb.AppendLine($"ROUND-TRIP MISMATCH: {path}");
        sb.AppendLine($"  original: {originalXml.Length:N0} bytes, re-encoded: {roundTripped.Length:N0} bytes");

        int firstDiff = -1;
        int max = Math.Min(originalXml.Length, roundTripped.Length);
        for (int i = 0; i < max; i++)
        {
            if (originalXml[i] != roundTripped[i]) { firstDiff = i; break; }
        }
        if (firstDiff == -1 && originalXml.Length != roundTripped.Length) firstDiff = max;

        if (firstDiff >= 0)
        {
            int ctxStart = Math.Max(0, firstDiff - 60);
            sb.AppendLine($"  first difference at char offset {firstDiff:N0}");
            sb.AppendLine($"  original : ...{originalXml.Substring(ctxStart, Math.Min(120, originalXml.Length - ctxStart))}...");
            sb.AppendLine($"  re-encoded: ...{roundTripped.Substring(ctxStart, Math.Min(120, roundTripped.Length - ctxStart))}...");
        }
        return new Result(false, sb.ToString());
    }

    public static Result Inspect(string path)
    {
        var sb = new StringBuilder();
        var doc = TsiDocument.LoadFile(path);
        foreach (var device in doc.Mappings.Devices.List)
        {
            sb.AppendLine($"Device: {device.Name}");
            sb.AppendLine($"  Target: {device.Data.Target.Target}");
            sb.AppendLine($"  Version: {device.Data.Version.Version} (rev {device.Data.Version.MappingFileRevision})");
            sb.AppendLine($"  Comment: {device.Data.Comment.Comment}");
            sb.AppendLine($"  InPort: '{device.Data.Ports.InPortName}'  OutPort: '{device.Data.Ports.OutPortName}'");
            sb.AppendLine($"  MidiIn definitions: {device.Data.MidiDefinitions.In.Definitions.Count}");
            sb.AppendLine($"  MidiOut definitions: {device.Data.MidiDefinitions.Out.Definitions.Count}");
            sb.AppendLine($"  Mappings: {device.Data.Mappings.List.Mappings.Count}");
            sb.AppendLine($"  MidiNoteBindings: {device.Data.Mappings.MidiBindings.Bindings.Count}");
            sb.AppendLine();

            foreach (var mapping in device.Data.Mappings.List.Mappings)
            {
                var binding = device.Data.Mappings.MidiBindings.Bindings
                    .FirstOrDefault(b => b.BindingId == mapping.MidiNoteBindingId);
                sb.AppendLine($"  Mapping: ControlId={mapping.TraktorControlId} Type={mapping.Type} " +
                              $"BindingId={mapping.MidiNoteBindingId} MidiNote='{binding?.MidiNote}'");
                var s = mapping.Settings;
                sb.AppendLine($"    ControllerType={s.ControllerType} InteractionMode={s.InteractionMode} Deck={s.Deck}");
                sb.AppendLine($"    Comment='{s.Comment}'");
            }
        }
        return new Result(true, sb.ToString());
    }

    public static Result MakeTestMapping(string sourcePath, string outputPath)
    {
        const int playPauseControlId = 100; // Deck Common > Play/Pause, per the Pro 4.5.1 command catalog
        const string targetNote = "Ch01.Note.C5"; // a high, rarely-mapped note -- unlikely to collide with a real mapping
        var sb = new StringBuilder();

        try
        {
            var doc = TsiDocument.LoadFile(sourcePath);
            var device = doc.Mappings.Devices.List.FirstOrDefault()
                ?? throw new InvalidOperationException("Source file has no devices.");

            var templateMapping = device.Data.Mappings.List.Mappings
                .FirstOrDefault(m => m.TraktorControlId == playPauseControlId)
                ?? throw new InvalidOperationException(
                    $"No existing mapping for control id {playPauseControlId} (Play/Pause) found to clone settings from.");

            bool noteAlreadyBound = device.Data.Mappings.MidiBindings.Bindings.Any(b => b.MidiNote == targetNote);
            if (noteAlreadyBound)
                throw new InvalidOperationException($"'{targetNote}' is already bound in the source file -- pick another.");

            bool noteDefinitionExists = device.Data.MidiDefinitions.In.Definitions.Any(d => d.MidiNote == targetNote);
            if (!noteDefinitionExists)
                throw new InvalidOperationException(
                    $"'{targetNote}' has no pre-existing MidiDefinition in the source file's Generic MIDI template -- pick another.");

            var templateBinding = device.Data.Mappings.MidiBindings.Bindings.First();
            int newBindingId = device.Data.Mappings.MidiBindings.Bindings.Max(b => b.BindingId) + 2;

            templateBinding.BindingId = newBindingId;
            templateBinding.MidiNote = targetNote;

            templateMapping.MidiNoteBindingId = newBindingId;
            templateMapping.Settings.Comment = "traktor4tsi example: Deck A Play/Pause (generated for import testing, not a real control)";

            device.Data.Mappings.List.Mappings.Clear();
            device.Data.Mappings.List.Mappings.Add(templateMapping);
            device.Data.Mappings.MidiBindings.Bindings.Clear();
            device.Data.Mappings.MidiBindings.Bindings.Add(templateBinding);

            device.Data.Ports.InPortName = "";
            device.Data.Ports.OutPortName = "";
            device.Data.Comment.Comment = "traktor4tsi example mapping -- safe to import and delete";

            doc.Mappings.Devices.List.Clear();
            doc.Mappings.Devices.List.Add(device);

            doc.Save(outputPath);

            sb.AppendLine($"Wrote {outputPath}");
            sb.AppendLine($"  Device: {device.Name}");
            sb.AppendLine($"  Mapping: Deck A Play/Pause (control id {playPauseControlId}) on MIDI note {targetNote}, channel 1");
            sb.AppendLine("  Ports blanked (assign after import). Everything else stripped from this device.");
            sb.AppendLine();
            sb.AppendLine("  Import via Traktor's Controller Manager -> Add... -> Import, point it at this file.");
            sb.AppendLine("  If Deck A's Play/Pause responds to MIDI Note C5 (channel 1) after mapping the ports,");
            sb.AppendLine("  the write path works end-to-end in real Traktor, not just in our own round-trip test.");
            return new Result(true, sb.ToString());
        }
        catch (Exception ex)
        {
            sb.AppendLine($"FAILED: {ex.GetType().Name}: {ex.Message}");
            return new Result(false, sb.ToString());
        }
    }

    public static Result GenerateFullMapping(string templatePath, string catalogPath, string outputPath)
    {
        var sb = new StringBuilder();
        try
        {
            var doc = TsiDocument.LoadFile(templatePath);
            var template = doc.Mappings.Devices.List.FirstOrDefault()
                ?? throw new InvalidOperationException("Template file has no devices.");

            var catalog = CommandCatalog.LoadFile(catalogPath);
            sb.AppendLine($"Catalog: Traktor {catalog.TraktorVersion}, {catalog.Commands.Count} commands");

            int inCount = catalog.Commands.Count(c => c.HasIn);
            int outCount = catalog.Commands.Count(c => c.HasOut);
            sb.AppendLine($"  {inCount} In mappings + {outCount} Out mappings = {inCount + outCount} total");

            var device = Traktor4Tsi.Core.MappingGenerator.GenerateFullMapping(
                template,
                catalog,
                $"traktor4tsi generated master mapping -- Traktor {catalog.TraktorVersion}, " +
                $"{catalog.Commands.Count} commands, generic starting-point settings -- refine per-control as needed");

            doc.Mappings.Devices.List.Clear();
            doc.Mappings.Devices.List.Add(device);

            doc.Save(outputPath);

            sb.AppendLine($"Wrote {outputPath}");
            sb.AppendLine($"  {device.Data.Mappings.List.Mappings.Count} mappings, " +
                          $"{device.Data.Mappings.MidiBindings.Bindings.Count} MIDI bindings");
            sb.AppendLine("  Ports blanked -- assign after import. Every control is a generic");
            sb.AppendLine("  default meant as a starting point, not a finished performance mapping.");
            return new Result(true, sb.ToString());
        }
        catch (Exception ex)
        {
            sb.AppendLine($"FAILED: {ex.GetType().Name}: {ex.Message}");
            return new Result(false, sb.ToString());
        }
    }

    public static Result GenerateQuadMapping(string templatePath, string catalogPath, string outputPath)
    {
        var sb = new StringBuilder();
        try
        {
            var doc = TsiDocument.LoadFile(templatePath);
            var template = doc.Mappings.Devices.List.FirstOrDefault()
                ?? throw new InvalidOperationException("Template file has no devices.");

            var catalog = CommandCatalog.LoadFile(catalogPath);
            sb.AppendLine($"Catalog: Traktor {catalog.TraktorVersion}, {catalog.Commands.Count} commands");

            var device = Traktor4Tsi.Core.MappingGenerator.GenerateQuadMapping(
                template,
                catalog,
                $"traktor4tsi generated quad mapping -- Traktor {catalog.TraktorVersion}, " +
                $"{catalog.Commands.Count} commands, every deck-target command on Decks A-D, every " +
                "FX-unit-target command on FX 1-4 -- generic starting-point settings, refine per-control as needed");

            doc.Mappings.Devices.List.Clear();
            doc.Mappings.Devices.List.Add(device);

            doc.Save(outputPath);

            sb.AppendLine($"Wrote {outputPath}");
            sb.AppendLine($"  {device.Data.Mappings.List.Mappings.Count} mappings, " +
                          $"{device.Data.Mappings.MidiBindings.Bindings.Count} MIDI bindings");
            sb.AppendLine("  Ports blanked -- assign after import. Every \"deck\"-target command has");
            sb.AppendLine("  Deck A/B/C/D instances; every \"FX unit\"-target command has FX 1/2/3/4");
            sb.AppendLine("  instances; everything else (global, remix deck, etc.) has one instance.");
            return new Result(true, sb.ToString());
        }
        catch (Exception ex)
        {
            sb.AppendLine($"FAILED: {ex.GetType().Name}: {ex.Message}");
            return new Result(false, sb.ToString());
        }
    }
}
