using Traktor4Tsi.Core;

if (args.Length < 1)
{
    PrintUsage();
    return 1;
}

return args[0] switch
{
    "roundtrip-check" when args.Length >= 2 => RoundtripCheck(args[1]),
    "inspect" when args.Length >= 2 => Inspect(args[1]),
    "make-test-mapping" when args.Length >= 3 => MakeTestMapping(args[1], args[2]),
    "generate-full-mapping" when args.Length >= 4 => GenerateFullMapping(args[1], args[2], args[3]),
    _ => PrintUsage(),
};

static int PrintUsage()
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  traktor4tsi roundtrip-check <path-to-tsi-file>");
    Console.WriteLine("    Loads the file, re-serializes the controller mapping blob, and reports");
    Console.WriteLine("    whether the result is byte-identical to the original. Read-only.");
    Console.WriteLine();
    Console.WriteLine("  traktor4tsi inspect <path-to-tsi-file>");
    Console.WriteLine("    Dumps every parsed Device/Mapping/MidiDefinition field. Read-only.");
    Console.WriteLine();
    Console.WriteLine("  traktor4tsi make-test-mapping <source-tsi-file> <output-tsi-file>");
    Console.WriteLine("    Builds a minimal, portable, non-personal test mapping (one Deck A");
    Console.WriteLine("    Play/Pause control on an unused MIDI note) by cloning real settings");
    Console.WriteLine("    from an existing mapping in the source file, for import-testing a");
    Console.WriteLine("    freshly WRITTEN file in real Traktor. Never modifies the source.");
    Console.WriteLine();
    Console.WriteLine("  traktor4tsi generate-full-mapping <template-tsi> <catalog-json> <output-tsi>");
    Console.WriteLine("    Builds a 'master mapping' covering every command in the catalog, both");
    Console.WriteLine("    In and Out where supported, each on its own CC slot. A generic starting");
    Console.WriteLine("    point meant to be refined per-control in Controller Manager, not a");
    Console.WriteLine("    finished performance mapping. Ports blanked, no personal data kept.");
    return 1;
}

static int RoundtripCheck(string path)
{
    string originalXml = File.ReadAllText(path);
    TsiDocument doc;
    try
    {
        doc = TsiDocument.Load(originalXml);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"FAILED to parse: {ex.GetType().Name}: {ex.Message}");
        return 2;
    }

    string roundTripped = doc.ToXml();
    if (roundTripped == originalXml)
    {
        Console.WriteLine($"ROUND-TRIP OK: {path}");
        Console.WriteLine($"  {originalXml.Length:N0} bytes, byte-identical after decode+re-encode.");
        return 0;
    }

    Console.WriteLine($"ROUND-TRIP MISMATCH: {path}");
    Console.WriteLine($"  original: {originalXml.Length:N0} bytes, re-encoded: {roundTripped.Length:N0} bytes");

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
        Console.WriteLine($"  first difference at char offset {firstDiff:N0}");
        Console.WriteLine($"  original : ...{originalXml.Substring(ctxStart, Math.Min(120, originalXml.Length - ctxStart))}...");
        Console.WriteLine($"  re-encoded: ...{roundTripped.Substring(ctxStart, Math.Min(120, roundTripped.Length - ctxStart))}...");
    }
    return 3;
}

static int Inspect(string path)
{
    var doc = TsiDocument.LoadFile(path);
    foreach (var device in doc.Mappings.Devices.List)
    {
        Console.WriteLine($"Device: {device.Name}");
        Console.WriteLine($"  Target: {device.Data.Target.Target}");
        Console.WriteLine($"  Version: {device.Data.Version.Version} (rev {device.Data.Version.MappingFileRevision})");
        Console.WriteLine($"  Comment: {device.Data.Comment.Comment}");
        Console.WriteLine($"  InPort: '{device.Data.Ports.InPortName}'  OutPort: '{device.Data.Ports.OutPortName}'");
        Console.WriteLine($"  MidiIn definitions: {device.Data.MidiDefinitions.In.Definitions.Count}");
        Console.WriteLine($"  MidiOut definitions: {device.Data.MidiDefinitions.Out.Definitions.Count}");
        Console.WriteLine($"  Mappings: {device.Data.Mappings.List.Mappings.Count}");
        Console.WriteLine($"  MidiNoteBindings: {device.Data.Mappings.MidiBindings.Bindings.Count}");
        Console.WriteLine();

        foreach (var mapping in device.Data.Mappings.List.Mappings)
        {
            var binding = device.Data.Mappings.MidiBindings.Bindings
                .FirstOrDefault(b => b.BindingId == mapping.MidiNoteBindingId);
            Console.WriteLine($"  Mapping: ControlId={mapping.TraktorControlId} Type={mapping.Type} " +
                               $"BindingId={mapping.MidiNoteBindingId} MidiNote='{binding?.MidiNote}'");
            var s = mapping.Settings;
            Console.WriteLine($"    ControllerType={s.ControllerType} InteractionMode={s.InteractionMode} Deck={s.Deck}");
            Console.WriteLine($"    AutoRepeat={s.AutoRepeat} Invert={s.Invert} SoftTakeover={s.SoftTakeover}");
            Console.WriteLine($"    RotarySensitivity={s.RotarySensitivity} RotaryAcceleration={s.RotaryAcceleration}");
            Console.WriteLine($"    SetValueTo={s.SetValueTo} Comment='{s.Comment}'");
            Console.WriteLine($"    Modifier1=({s.ModifierOneId},{s.ModifierOneValue}) Modifier2=({s.ModifierTwoId},{s.ModifierTwoValue})");
            Console.WriteLine($"    LedRange=[{s.LedMinControllerRange},{s.LedMaxControllerRange}] MidiRange=[{s.LedMinMidiRange},{s.LedMaxMidiRange}] Invert={s.LedInvert} Blend={s.LedBlend}");
            Console.WriteLine($"    Resolution={s.Resolution}");
            Console.WriteLine($"    Unknowns: 1={s.Unknown1} 10={s.Unknown10} 11={s.Unknown11} 15={s.Unknown15} 18={s.Unknown18} 20={s.Unknown20} 22={s.Unknown22} 29={s.Unknown29} 30={s.Unknown30}");
            Console.WriteLine();
        }

        Console.WriteLine("  Sample MidiDefinitions (first 5 In):");
        foreach (var def in device.Data.MidiDefinitions.In.Definitions.Take(5))
        {
            Console.WriteLine($"    MidiNote='{def.MidiNote}' Unknown1={def.Unknown1} Unknown2={def.Unknown2} " +
                               $"Velocity={def.Velocity} EncoderMode={def.EncoderMode} ControlId={def.ControlId}");
        }
    }
    return 0;
}

static int MakeTestMapping(string sourcePath, string outputPath)
{
    const int playPauseControlId = 100; // Deck Common > Play/Pause, per the Pro 4.5.1 command catalog
    const string targetNote = "Ch01.Note.C5"; // a high, rarely-mapped note -- unlikely to collide with a real mapping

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

    // Keep ONLY our one synthetic mapping/binding -- everything else about this
    // device (including its full MidiDefinitions template, which is Traktor's
    // own generic CC/Note matrix, not personal data) is left untouched.
    device.Data.Mappings.List.Mappings.Clear();
    device.Data.Mappings.List.Mappings.Add(templateMapping);
    device.Data.Mappings.MidiBindings.Bindings.Clear();
    device.Data.Mappings.MidiBindings.Bindings.Add(templateBinding);

    // Blank the ports so the file is portable to any machine -- the user
    // assigns real In/Out ports themselves after importing.
    device.Data.Ports.InPortName = "";
    device.Data.Ports.OutPortName = "";
    device.Data.Comment.Comment = "traktor4tsi example mapping -- safe to import and delete";

    // Keep only this one device, in case the source had several.
    doc.Mappings.Devices.List.Clear();
    doc.Mappings.Devices.List.Add(device);

    doc.Save(outputPath);

    Console.WriteLine($"Wrote {outputPath}");
    Console.WriteLine($"  Device: {device.Name}");
    Console.WriteLine($"  Mapping: Deck A Play/Pause (control id {playPauseControlId}) on MIDI note {targetNote}, channel 1");
    Console.WriteLine($"  Ports blanked (assign after import). Everything else stripped from this device.");
    Console.WriteLine();
    Console.WriteLine("  Import via Traktor's Controller Manager -> Add... -> Import, point it at this file.");
    Console.WriteLine("  If Deck A's Play/Pause responds to MIDI Note C5 (channel 1) after mapping the ports,");
    Console.WriteLine("  the write path works end-to-end in real Traktor, not just in our own round-trip test.");
    return 0;
}

static int GenerateFullMapping(string templatePath, string catalogPath, string outputPath)
{
    var doc = TsiDocument.LoadFile(templatePath);
    var template = doc.Mappings.Devices.List.FirstOrDefault()
        ?? throw new InvalidOperationException("Template file has no devices.");

    var catalog = CommandCatalog.LoadFile(catalogPath);
    Console.WriteLine($"Catalog: Traktor {catalog.TraktorVersion}, {catalog.Commands.Count} commands");

    int inCount = catalog.Commands.Count(c => c.HasIn);
    int outCount = catalog.Commands.Count(c => c.HasOut);
    Console.WriteLine($"  {inCount} In mappings + {outCount} Out mappings = {inCount + outCount} total");

    var device = MappingGenerator.GenerateFullMapping(
        template,
        catalog,
        $"traktor4tsi generated master mapping -- Traktor {catalog.TraktorVersion}, " +
        $"{catalog.Commands.Count} commands, generic starting-point settings -- refine per-control as needed");

    doc.Mappings.Devices.List.Clear();
    doc.Mappings.Devices.List.Add(device);

    doc.Save(outputPath);

    Console.WriteLine($"Wrote {outputPath}");
    Console.WriteLine($"  {device.Data.Mappings.List.Mappings.Count} mappings, " +
                       $"{device.Data.Mappings.MidiBindings.Bindings.Count} MIDI bindings");
    Console.WriteLine("  Ports blanked -- assign after import. Every control is a generic");
    Console.WriteLine("  default (see README for the kind -> Controller Type/Interaction Mode");
    Console.WriteLine("  table) meant as a starting point, not a finished performance mapping.");
    return 0;
}
