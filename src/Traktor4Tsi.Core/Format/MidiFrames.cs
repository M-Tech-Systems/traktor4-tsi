using Traktor4Tsi.Core.Io;

namespace Traktor4Tsi.Core.Format;

public sealed class MidiDefinitionsContainer : Frame
{
    public MidiDefinitionsContainer(Stream stream) : base(stream)
    {
        In = new MidiInDefinitions(stream);
        Out = new MidiOutDefinitions(stream);
    }

    public MidiInDefinitions In { get; }
    public MidiOutDefinitions Out { get; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        In.Write(writer);
        Out.Write(writer);
        writer.EndFrame();
    }
}

public sealed class MidiInDefinitions : Frame
{
    public MidiInDefinitions(Stream stream) : base(stream)
    {
        int count = stream.ReadInt32BE();
        Definitions = new List<MidiDefinition>(count);
        for (int i = 0; i < count; i++) Definitions.Add(new MidiDefinition(stream));
    }

    public List<MidiDefinition> Definitions { get; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteInt32BE(Definitions.Count);
        foreach (var d in Definitions) d.Write(writer);
        writer.EndFrame();
    }
}

public sealed class MidiOutDefinitions : Frame
{
    public MidiOutDefinitions(Stream stream) : base(stream)
    {
        int count = stream.ReadInt32BE();
        Definitions = new List<MidiDefinition>(count);
        for (int i = 0; i < count; i++) Definitions.Add(new MidiDefinition(stream));
    }

    public List<MidiDefinition> Definitions { get; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteInt32BE(Definitions.Count);
        foreach (var d in Definitions) d.Write(writer);
        writer.EndFrame();
    }
}

/// <summary>
/// One physical MIDI note/CC binding referenced by id from a <see cref="Mapping"/>.
/// </summary>
public sealed class MidiDefinition : Frame
{
    public MidiDefinition(Stream stream) : base(stream)
    {
        MidiNote = stream.ReadWideStringBE();
        Unknown1 = stream.ReadInt32BE();
        Unknown2 = stream.ReadInt32BE();
        Velocity = stream.ReadFloatBE();
        EncoderMode = (MidiEncoderMode)stream.ReadInt32BE();
        ControlId = stream.ReadInt32BE();
    }

    public string MidiNote { get; set; }
    public int Unknown1 { get; set; }
    public int Unknown2 { get; set; }
    public float Velocity { get; set; }
    public MidiEncoderMode EncoderMode { get; set; }

    /// <summary>
    /// For NI's own devices this identifies the physical control (shared by
    /// e.g. both Shift keys on a Kontrol S4); otherwise 0xFFFFFFFF.
    /// </summary>
    public int ControlId { get; set; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteWideStringBE(MidiNote);
        writer.WriteInt32BE(Unknown1);
        writer.WriteInt32BE(Unknown2);
        writer.WriteFloatBE(Velocity);
        writer.WriteInt32BE((int)EncoderMode);
        writer.WriteInt32BE(ControlId);
        writer.EndFrame();
    }
}

public sealed class MidiNoteBindingList : Frame
{
    public MidiNoteBindingList(Stream stream) : base(stream)
    {
        int count = stream.ReadInt32BE();
        Bindings = new List<MidiNoteBinding>(count);
        for (int i = 0; i < count; i++) Bindings.Add(new MidiNoteBinding(stream));
    }

    public List<MidiNoteBinding> Bindings { get; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteInt32BE(Bindings.Count);
        foreach (var b in Bindings) b.Write(writer);
        writer.EndFrame();
    }
}

/// <summary>Join table entry linking a <see cref="Mapping"/> to a human-readable MIDI note/CC label.</summary>
public sealed class MidiNoteBinding : Frame
{
    public MidiNoteBinding(Stream stream) : base(stream)
    {
        BindingId = stream.ReadInt32BE();
        MidiNote = stream.ReadWideStringBE();
    }

    public MidiNoteBinding(string frameId, int bindingId, string midiNote) : base(frameId)
    {
        BindingId = bindingId;
        MidiNote = midiNote;
    }

    public int BindingId { get; set; }
    public string MidiNote { get; set; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteInt32BE(BindingId);
        writer.WriteWideStringBE(MidiNote);
        writer.EndFrame();
    }
}
