using Traktor4Tsi.Core.Format;

namespace Traktor4Tsi.Core;

/// <summary>
/// Builds a "master mapping" Device covering every command in a
/// <see cref="CommandCatalog"/>, both In and Out where the catalog says a
/// command supports it. Defaults are deliberately generic -- a sensible
/// starting point meant to be refined per-control in Controller Manager,
/// not a finished performance mapping. All Controller Type / Interaction
/// Mode choices below are picked from the catalog's own documented "kind"
/// field (see data/traktor_commands_catalog_v4.5.1.json's legend), not guessed.
/// </summary>
public static class MappingGenerator
{
    /// <summary>
    /// Every mapping is assigned a unique (channel, CC) slot, scanning
    /// channels 1-16 x CC 0-127 in order. 877 mappings (417 In + 460 Out, at
    /// time of writing against the 524-command v4.5.1 catalog) fit in the
    /// first 7 channels of this 2048-slot space with room to spare -- no
    /// Note-based bindings needed, which keeps every assignment uniform.
    /// </summary>
    public static Device GenerateFullMapping(Device template, CommandCatalog catalog, string deviceComment)
    {
        var templateMapping = template.Data.Mappings.List.Mappings.FirstOrDefault()
            ?? throw new InvalidOperationException("Template device has no mappings to copy FrameIds from.");
        var templateBinding = template.Data.Mappings.MidiBindings.Bindings.FirstOrDefault()
            ?? throw new InvalidOperationException("Template device has no MIDI bindings to copy FrameIds from.");
        var templateSettings = templateMapping.Settings;

        string mappingFrameId = templateMapping.FrameId;
        string settingsFrameId = templateSettings.FrameId;
        string bindingFrameId = templateBinding.FrameId;

        var availableCcNotes = new HashSet<string>(
            template.Data.MidiDefinitions.In.Definitions.Select(d => d.MidiNote));

        var newMappings = new List<Mapping>();
        var newBindings = new List<MidiNoteBinding>();

        int slotIndex = 0;
        int bindingId = 1;

        foreach (var command in catalog.Commands)
        {
            if (command.HasIn)
                Add(command, MappingType.In);
            if (command.HasOut)
                Add(command, MappingType.Out);
        }

        void Add(CatalogCommand command, MappingType type)
        {
            int channel = (slotIndex / 128) + 1;
            int cc = slotIndex % 128;
            slotIndex++;
            if (channel > 16)
                throw new InvalidOperationException(
                    $"Ran out of MIDI slots (channel {channel} > 16) at command '{command.Name}' (id {command.Id}). " +
                    "The catalog grew past what fits in CC-only addressing -- extend to Note-based slots.");

            string midiNote = $"Ch{channel:D2}.CC.{cc:D3}";
            if (!availableCcNotes.Contains(midiNote))
                throw new InvalidOperationException(
                    $"'{midiNote}' has no corresponding entry in the template's MidiDefinitions -- " +
                    "the template device's generic CC/Note matrix doesn't cover this slot.");

            var (controllerType, interactionMode) = PickDefaults(command, type);

            var settings = new MappingSettings(
                settingsFrameId,
                controllerType,
                interactionMode,
                deck: MappingTargetDeck.AorFx1orRemixDeck1Slot1OrGlobal,
                comment: $"traktor4tsi generated: {command.Name} ({command.Section})");

            int thisBindingId = bindingId;
            bindingId += 2; // real files use odd, incrementing-by-2 binding ids; mirrored here, not required by the format

            newBindings.Add(new MidiNoteBinding(bindingFrameId, thisBindingId, midiNote));
            newMappings.Add(new Mapping(mappingFrameId, thisBindingId, type, command.Id, settings));
        }

        template.Data.Mappings.List.Mappings.Clear();
        template.Data.Mappings.List.Mappings.AddRange(newMappings);
        template.Data.Mappings.MidiBindings.Bindings.Clear();
        template.Data.Mappings.MidiBindings.Bindings.AddRange(newBindings);

        template.Data.Comment.Comment = deviceComment;
        template.Data.Ports.InPortName = "";
        template.Data.Ports.OutPortName = "";

        return template;
    }

    /// <summary>
    /// MappingTargetDeck's first four values (0-3) are overloaded by
    /// Traktor itself: for a "deck" command they mean Track Deck A/B/C/D
    /// (4 is Traktor's own deck ceiling); for an "FX unit" command the
    /// exact same four values mean FX Unit 1/2/3/4. Driven by the
    /// catalog's own "target" field (data/traktor_commands_catalog_v4.5.1.json),
    /// not a guess from section names -- "global"-target commands have no
    /// per-instance meaning at all and get exactly one mapping, same as
    /// GenerateFullMapping. "remix deck"-target commands are deliberately
    /// left single-instance: Remix Decks have their own, separate
    /// 4-decks-x-4-slots addressing (RemixDeck2/3/4 Slot1-4, on top of
    /// 0-3 meaning Remix Deck 1's own four slots), a different shape than
    /// a simple quad-deck expansion, and ResidentSet doesn't use Remix
    /// Decks at all -- out of scope here, can be added later if needed.
    /// </summary>
    private static readonly HashSet<string> QuadExpandedTargets = new(StringComparer.Ordinal)
    {
        "deck", "FX unit",
    };

    private static readonly MappingTargetDeck[] QuadDeckValues =
    {
        MappingTargetDeck.AorFx1orRemixDeck1Slot1OrGlobal,
        MappingTargetDeck.BorFx2orRemixDeck1Slot2,
        MappingTargetDeck.CorFx3orRemixDeck1Slot3,
        MappingTargetDeck.DorFx4orRemixDeck1Slot4,
    };

    private static readonly string[] QuadDeckLabels = { "A", "B", "C", "D" };

    /// <summary>
    /// Commands whose catalog "values" enumerate a fixed list (here:
    /// "---", "HotCue 1".."HotCue 8") where each entry needs its own
    /// mapping instance to be independently triggerable -- the Deck axis
    /// alone isn't enough. Currently just "Select/Set+Store Hotcue" (id
    /// 2328), the one ResidentSet actually needs; "Delete Hotcue" (id
    /// 2331) has the identical range/values shape and would generalize
    /// the same way if ever needed, left out for now since it's untested.
    /// </summary>
    private static readonly HashSet<int> HotcueValueCommandIds = new() { 2328 };

    /// <summary>Traktor's hotcue ceiling (HotCue 1-8); SetValueTo 0-7.</summary>
    private const int HotcueCount = 8;

    /// <summary>
    /// Same as <see cref="GenerateFullMapping"/> for pass 1 (identical CC
    /// layout for every command on Deck/Fx-slot 1, so an already-imported
    /// master or dual-deck mapping's existing bindings don't move), but
    /// appends 3 more instances -- slots 2, 3, 4 -- for every command whose
    /// catalog "target" is in <see cref="QuadExpandedTargets"/>, on new CC
    /// slots continuing after the first pass. Built because a plain master
    /// mapping only ever targets Deck A / FX Unit 1 for per-deck/per-unit
    /// commands (confirmed against a real Traktor Pro 4.5.1 live test,
    /// 2026-12-03): Traktor tops out at 4 decks and 4 FX units, so this is
    /// the full exposed surface -- wire it all once, never touch Controller
    /// Manager again for a new deck or FX unit.
    /// </summary>
    public static Device GenerateQuadMapping(Device template, CommandCatalog catalog, string deviceComment)
    {
        var templateMapping = template.Data.Mappings.List.Mappings.FirstOrDefault()
            ?? throw new InvalidOperationException("Template device has no mappings to copy FrameIds from.");
        var templateBinding = template.Data.Mappings.MidiBindings.Bindings.FirstOrDefault()
            ?? throw new InvalidOperationException("Template device has no MIDI bindings to copy FrameIds from.");
        var templateSettings = templateMapping.Settings;

        string mappingFrameId = templateMapping.FrameId;
        string settingsFrameId = templateSettings.FrameId;
        string bindingFrameId = templateBinding.FrameId;

        var availableCcNotes = new HashSet<string>(
            template.Data.MidiDefinitions.In.Definitions.Select(d => d.MidiNote));

        var newMappings = new List<Mapping>();
        var newBindings = new List<MidiNoteBinding>();

        int slotIndex = 0;
        int bindingId = 1;

        string NextMidiNote(CatalogCommand command)
        {
            int channel = (slotIndex / 128) + 1;
            int cc = slotIndex % 128;
            slotIndex++;
            if (channel > 16)
                throw new InvalidOperationException(
                    $"Ran out of MIDI slots (channel {channel} > 16) at command '{command.Name}' (id {command.Id}). " +
                    "The catalog + quad expansion grew past what fits in CC-only addressing -- extend to Note-based slots.");

            string midiNote = $"Ch{channel:D2}.CC.{cc:D3}";
            if (!availableCcNotes.Contains(midiNote))
                throw new InvalidOperationException(
                    $"'{midiNote}' has no corresponding entry in the template's MidiDefinitions -- " +
                    "the template device's generic CC/Note matrix doesn't cover this slot.");
            return midiNote;
        }

        void Add(CatalogCommand command, MappingType type, MappingTargetDeck deck, string commentSuffix,
                 float setValueTo = 0)
        {
            string midiNote = NextMidiNote(command);
            var (controllerType, interactionMode) = PickDefaults(command, type);

            var settings = new MappingSettings(
                settingsFrameId,
                controllerType,
                interactionMode,
                deck: deck,
                setValueTo: setValueTo,
                comment: $"traktor4tsi generated: {command.Name} ({command.Section}){commentSuffix}");

            int thisBindingId = bindingId;
            bindingId += 2;

            newBindings.Add(new MidiNoteBinding(bindingFrameId, thisBindingId, midiNote));
            newMappings.Add(new Mapping(mappingFrameId, thisBindingId, type, command.Id, settings));
        }

        // Pass 1: slot 1 (Deck A / FX Unit 1 / Global, as applicable) --
        // identical to GenerateFullMapping's single pass, same CC order
        // for EVERY command, so nothing downstream in catalog order
        // shifts slots. Hotcue-value commands (expanded separately below)
        // still RESERVE their slot here (NextMidiNote, same as full
        // mapping would consume) to keep that numbering guarantee, but
        // don't emit a mapping for it -- a single generic no-value
        // instance isn't independently useful and the real ones come
        // from the dedicated expansion pass further down.
        foreach (var command in catalog.Commands)
        {
            if (HotcueValueCommandIds.Contains(command.Id))
            {
                if (command.HasIn)
                    NextMidiNote(command);
                if (command.HasOut)
                    NextMidiNote(command);
                continue;
            }
            if (command.HasIn)
                Add(command, MappingType.In, QuadDeckValues[0], "");
            if (command.HasOut)
                Add(command, MappingType.Out, QuadDeckValues[0], "");
        }

        // Passes 2-4: slots B/C/D (or FX 2/3/4), only for commands whose
        // catalog target says a second/third/fourth instance means
        // something real. Same reservation treatment for hotcue-value
        // commands as pass 1.
        for (int slot = 1; slot < QuadDeckValues.Length; slot++)
        {
            string suffix = $" [slot {QuadDeckLabels[slot]}]";
            foreach (var command in catalog.Commands)
            {
                if (command.Target is null || !QuadExpandedTargets.Contains(command.Target))
                    continue;
                if (HotcueValueCommandIds.Contains(command.Id))
                {
                    if (command.HasIn)
                        NextMidiNote(command);
                    if (command.HasOut)
                        NextMidiNote(command);
                    continue;
                }
                if (command.HasIn)
                    Add(command, MappingType.In, QuadDeckValues[slot], suffix);
                if (command.HasOut)
                    Add(command, MappingType.Out, QuadDeckValues[slot], suffix);
            }
        }

        // Hotcue-value expansion (additive, on top of the generic
        // instances passes 1-4 already produced above): "Select/Set+Store
        // Hotcue" is a single catalog command whose actual target hotcue
        // (1-8) is a separate "Value" parameter in Mapping Details, not
        // the Deck field -- the catalog's own range (min -1 / max 7,
        // "---"/HotCue 1-8) confirms this, and SetValueTo is the binary
        // field that already exists in MappingSettings for exactly this
        // purpose ("Builds brand-new settings... setValueTo" -- see
        // MappingSettings' constructor). 0 = HotCue 1 ... 7 = HotCue 8
        // (catalog's -1/"---" = "no hotcue selected" is deliberately
        // never emitted here). 8 hotcues x 4 decks = 32 instances per
        // direction. VERIFY after import: Controller Manager's Mapping
        // Details "Value" dropdown should show the matching "HotCue N"
        // for each generated row -- this binary-field mapping is inferred
        // from the catalog's documented range, not yet independently
        // confirmed in Traktor's own UI the way the Deck-field expansion was.
        foreach (var command in catalog.Commands)
        {
            if (!HotcueValueCommandIds.Contains(command.Id))
                continue;
            for (int slot = 0; slot < QuadDeckValues.Length; slot++)
            {
                string deckSuffix = slot == 0 ? "" : $" [slot {QuadDeckLabels[slot]}]";
                for (int hotcue = 0; hotcue < HotcueCount; hotcue++)
                {
                    string suffix = $"{deckSuffix} [HotCue {hotcue + 1}]";
                    if (command.HasIn)
                        Add(command, MappingType.In, QuadDeckValues[slot], suffix, setValueTo: hotcue);
                    if (command.HasOut)
                        Add(command, MappingType.Out, QuadDeckValues[slot], suffix, setValueTo: hotcue);
                }
            }
        }

        template.Data.Mappings.List.Mappings.Clear();
        template.Data.Mappings.List.Mappings.AddRange(newMappings);
        template.Data.Mappings.MidiBindings.Bindings.Clear();
        template.Data.Mappings.MidiBindings.Bindings.AddRange(newBindings);

        template.Data.Comment.Comment = deviceComment;
        template.Data.Ports.InPortName = "";
        template.Data.Ports.OutPortName = "";

        return template;
    }

    /// <summary>
    /// Maps the catalog's "kind" to a Controller Type / Interaction Mode pair.
    /// Out-direction mappings always use Led/Output regardless of kind, since
    /// that's what feedback mappings use throughout the real file we validated
    /// against. In-direction defaults follow the catalog's own kind legend.
    /// </summary>
    private static (MappingControllerType, MappingInteractionMode) PickDefaults(CatalogCommand command, MappingType type)
    {
        if (type == MappingType.Out)
            return (MappingControllerType.Led, MappingInteractionMode.Output);

        return command.Kind switch
        {
            "one-shot" => (MappingControllerType.Button, MappingInteractionMode.Trigger),
            "gate" => (MappingControllerType.Button, MappingInteractionMode.Hold),
            "hold-with-value" => (MappingControllerType.Button, MappingInteractionMode.Hold),
            "switch" => (MappingControllerType.Button, MappingInteractionMode.Toggle),
            "readout" => (MappingControllerType.Led, MappingInteractionMode.Output),
            "continuous" or "level" or "nudge" => (MappingControllerType.FaderOrKnob, MappingInteractionMode.Direct),
            "selector" or "step-list" or "direct-reset-list" or "direct-only-list" =>
                (MappingControllerType.FaderOrKnob, MappingInteractionMode.Direct),
            _ => (MappingControllerType.Button, MappingInteractionMode.Direct),
        };
    }
}
