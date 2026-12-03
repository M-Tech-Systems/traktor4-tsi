using Traktor4Tsi.Core.Io;

namespace Traktor4Tsi.Core.Format;

public sealed class MappingsContainer : Frame
{
    public MappingsContainer(Stream stream) : base(stream)
    {
        List = new MappingsList(stream);
        MidiBindings = new MidiNoteBindingList(stream);
    }

    public MappingsList List { get; }
    public MidiNoteBindingList MidiBindings { get; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        List.Write(writer);
        MidiBindings.Write(writer);
        writer.EndFrame();
    }
}

public sealed class MappingsList : Frame
{
    public MappingsList(Stream stream) : base(stream)
    {
        int count = stream.ReadInt32BE();
        Mappings = new List<Mapping>(count);
        for (int i = 0; i < count; i++) Mappings.Add(new Mapping(stream));
    }

    public List<Mapping> Mappings { get; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteInt32BE(Mappings.Count);
        foreach (var m in Mappings) m.Write(writer);
        writer.EndFrame();
    }
}

/// <summary>
/// One Controller Manager row: which physical MIDI binding, In or Out,
/// which Traktor control, and all the settings (type/mode/deck/etc.)
/// from the Device Mapping panel.
/// </summary>
public sealed class Mapping : Frame
{
    public Mapping(Stream stream) : base(stream)
    {
        MidiNoteBindingId = stream.ReadInt32BE();
        Type = (MappingType)stream.ReadInt32BE();
        TraktorControlId = stream.ReadInt32BE();
        Settings = new MappingSettings(stream);
    }

    /// <summary>Builds a brand-new mapping. <paramref name="frameId"/> should be copied from an existing real Mapping's FrameId (see MappingGenerator).</summary>
    public Mapping(string frameId, int midiNoteBindingId, MappingType type, int traktorControlId, MappingSettings settings)
        : base(frameId)
    {
        MidiNoteBindingId = midiNoteBindingId;
        Type = type;
        TraktorControlId = traktorControlId;
        Settings = settings;
    }

    public int MidiNoteBindingId { get; set; }
    public MappingType Type { get; set; }

    /// <summary>The Traktor command id -- joins to <c>data/traktor_commands_catalog_v4.5.1.json</c>.</summary>
    public int TraktorControlId { get; set; }

    public MappingSettings Settings { get; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteInt32BE(MidiNoteBindingId);
        writer.WriteInt32BE((int)Type);
        writer.WriteInt32BE(TraktorControlId);
        Settings.Write(writer);
        writer.EndFrame();
    }
}

/// <summary>
/// The Controller Type / Interaction Mode / Deck / modifiers / LED-range
/// fields from the Device Mapping panel, in on-disk order. Several fields
/// are still unlabelled ("Unknown*") because ivanz's notes never pinned
/// down their purpose; they are preserved byte-for-byte either way.
/// </summary>
public sealed class MappingSettings : Frame
{
    public MappingSettings(Stream stream) : base(stream)
    {
        Unknown1 = stream.ReadInt32BE();
        ControllerType = (MappingControllerType)stream.ReadInt32BE();
        InteractionMode = (MappingInteractionMode)stream.ReadInt32BE();
        Deck = (MappingTargetDeck)stream.ReadInt32BE();
        AutoRepeat = stream.ReadBoolBE();
        Invert = stream.ReadBoolBE();
        SoftTakeover = stream.ReadBoolBE();
        RotarySensitivity = stream.ReadFloatBE();
        RotaryAcceleration = stream.ReadFloatBE();
        Unknown10 = stream.ReadInt32BE();
        Unknown11 = stream.ReadInt32BE();
        SetValueTo = stream.ReadFloatBE();
        Comment = stream.ReadWideStringBE();
        ModifierOneId = stream.ReadInt32BE();
        Unknown15 = stream.ReadInt32BE();
        ModifierOneValue = stream.ReadInt32BE();
        ModifierTwoId = stream.ReadInt32BE();
        Unknown18 = stream.ReadInt32BE();
        ModifierTwoValue = stream.ReadInt32BE();
        Unknown20 = stream.ReadInt32BE();
        LedMinControllerRange = stream.ReadFloatBE();
        Unknown22 = stream.ReadInt32BE();
        LedMaxControllerRange = stream.ReadFloatBE();
        LedMinMidiRange = stream.ReadInt32BE();
        LedMaxMidiRange = stream.ReadInt32BE();
        LedInvert = stream.ReadInt32BE();
        LedBlend = stream.ReadInt32BE();
        Unknown29 = stream.ReadInt32BE();
        Resolution = (MappingResolution)stream.ReadInt32BE();
        Unknown30 = stream.ReadInt32BE();
    }

    /// <summary>
    /// Builds brand-new settings with sane defaults for the still-unlabelled
    /// "Unknown*" fields, copied from values observed in real Traktor-written
    /// mappings (not invented) -- see MappingGenerator for the actual values used.
    /// </summary>
    public MappingSettings(
        string frameId,
        MappingControllerType controllerType,
        MappingInteractionMode interactionMode,
        MappingTargetDeck deck,
        string comment = "",
        int unknown1 = 4,
        float rotarySensitivity = 5,
        float rotaryAcceleration = 0,
        int unknown10 = 1,
        int unknown11 = 1,
        float setValueTo = 0,
        float ledMinControllerRange = 0,
        float ledMaxControllerRange = 1,
        int ledMinMidiRange = 0,
        int ledMaxMidiRange = 127,
        int ledBlend = 1,
        MappingResolution resolution = MappingResolution.Coarse,
        int unknown22 = 2,
        int unknown29 = 2)
        : base(frameId)
    {
        Unknown1 = unknown1;
        ControllerType = controllerType;
        InteractionMode = interactionMode;
        Deck = deck;
        AutoRepeat = false;
        Invert = false;
        SoftTakeover = false;
        RotarySensitivity = rotarySensitivity;
        RotaryAcceleration = rotaryAcceleration;
        Unknown10 = unknown10;
        Unknown11 = unknown11;
        SetValueTo = setValueTo;
        Comment = comment;
        ModifierOneId = 0;
        Unknown15 = 0;
        ModifierOneValue = 0;
        ModifierTwoId = 0;
        Unknown18 = 0;
        ModifierTwoValue = 0;
        Unknown20 = 0;
        LedMinControllerRange = ledMinControllerRange;
        Unknown22 = unknown22;
        LedMaxControllerRange = ledMaxControllerRange;
        LedMinMidiRange = ledMinMidiRange;
        LedMaxMidiRange = ledMaxMidiRange;
        LedInvert = 0;
        LedBlend = ledBlend;
        Unknown29 = unknown29;
        Resolution = resolution;
        Unknown30 = 0;
    }

    public int Unknown1 { get; set; }
    public MappingControllerType ControllerType { get; set; }
    public MappingInteractionMode InteractionMode { get; set; }
    public MappingTargetDeck Deck { get; set; }
    public bool AutoRepeat { get; set; }
    public bool Invert { get; set; }
    public bool SoftTakeover { get; set; }

    /// <summary>1% in the Traktor UI corresponds to 0.5f; Traktor sets 300% / 15f when Interaction Mode is Direct.</summary>
    public float RotarySensitivity { get; set; }
    public float RotaryAcceleration { get; set; }
    public int Unknown10 { get; set; }
    public int Unknown11 { get; set; }
    public float SetValueTo { get; set; }
    public string Comment { get; set; }
    public int ModifierOneId { get; set; }
    public int Unknown15 { get; set; }
    public int ModifierOneValue { get; set; }
    public int ModifierTwoId { get; set; }
    public int Unknown18 { get; set; }
    public int ModifierTwoValue { get; set; }
    public int Unknown20 { get; set; }
    public float LedMinControllerRange { get; set; }
    public int Unknown22 { get; set; }
    public float LedMaxControllerRange { get; set; }
    public int LedMinMidiRange { get; set; }
    public int LedMaxMidiRange { get; set; }
    public int LedInvert { get; set; }
    public int LedBlend { get; set; }
    public int Unknown29 { get; set; }
    public MappingResolution Resolution { get; set; }
    public int Unknown30 { get; set; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteInt32BE(Unknown1);
        writer.WriteInt32BE((int)ControllerType);
        writer.WriteInt32BE((int)InteractionMode);
        writer.WriteInt32BE((int)Deck);
        writer.WriteBoolBE(AutoRepeat);
        writer.WriteBoolBE(Invert);
        writer.WriteBoolBE(SoftTakeover);
        writer.WriteFloatBE(RotarySensitivity);
        writer.WriteFloatBE(RotaryAcceleration);
        writer.WriteInt32BE(Unknown10);
        writer.WriteInt32BE(Unknown11);
        writer.WriteFloatBE(SetValueTo);
        writer.WriteWideStringBE(Comment);
        writer.WriteInt32BE(ModifierOneId);
        writer.WriteInt32BE(Unknown15);
        writer.WriteInt32BE(ModifierOneValue);
        writer.WriteInt32BE(ModifierTwoId);
        writer.WriteInt32BE(Unknown18);
        writer.WriteInt32BE(ModifierTwoValue);
        writer.WriteInt32BE(Unknown20);
        writer.WriteFloatBE(LedMinControllerRange);
        writer.WriteInt32BE(Unknown22);
        writer.WriteFloatBE(LedMaxControllerRange);
        writer.WriteInt32BE(LedMinMidiRange);
        writer.WriteInt32BE(LedMaxMidiRange);
        writer.WriteInt32BE(LedInvert);
        writer.WriteInt32BE(LedBlend);
        writer.WriteInt32BE(Unknown29);
        writer.WriteInt32BE((int)Resolution);
        writer.WriteInt32BE(Unknown30);
        writer.EndFrame();
    }
}
