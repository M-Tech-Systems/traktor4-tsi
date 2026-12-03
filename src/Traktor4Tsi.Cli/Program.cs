using Traktor4Tsi.Core;

if (args.Length < 1)
{
    PrintUsage();
    return 1;
}

return args[0] switch
{
    "roundtrip-check" when args.Length >= 2 => Run(Operations.RoundtripCheck(args[1])),
    "inspect" when args.Length >= 2 => Run(Operations.Inspect(args[1])),
    "make-test-mapping" when args.Length >= 3 => Run(Operations.MakeTestMapping(args[1], args[2])),
    "generate-full-mapping" when args.Length >= 4 => Run(Operations.GenerateFullMapping(args[1], args[2], args[3])),
    "generate-quad-mapping" when args.Length >= 4 => Run(Operations.GenerateQuadMapping(args[1], args[2], args[3])),
    _ => PrintUsage(),
};

static int Run(Operations.Result result)
{
    Console.WriteLine(result.Report);
    return result.Success ? 0 : 2;
}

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
    Console.WriteLine();
    Console.WriteLine("  traktor4tsi generate-quad-mapping <template-tsi> <catalog-json> <output-tsi>");
    Console.WriteLine("    Same as generate-full-mapping, but every catalog command whose \"target\"");
    Console.WriteLine("    is \"deck\" gets 4 instances (Decks A/B/C/D -- Traktor's own deck ceiling),");
    Console.WriteLine("    and every \"FX unit\"-target command gets 4 instances (FX 1/2/3/4), each");
    Console.WriteLine("    on its own new CC slot. A plain master mapping only ever targets Deck A /");
    Console.WriteLine("    FX Unit 1 for these (confirmed against real Traktor Pro 4.5.1) -- this is");
    Console.WriteLine("    the full exposed surface, wired once. Everything else (global, browser,");
    Console.WriteLine("    remix deck, etc.) keeps one instance, same CC layout as generate-full-mapping.");
    Console.WriteLine();
    Console.WriteLine("  A GUI wrapping these same operations also exists: Traktor4Tsi.Gui.");
    return 1;
}
