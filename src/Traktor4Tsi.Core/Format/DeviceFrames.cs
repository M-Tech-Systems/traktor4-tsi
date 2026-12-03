using Traktor4Tsi.Core.Io;

namespace Traktor4Tsi.Core.Format;

/// <summary>Top-level container: a version/count marker (<see cref="Dioi"/>) then the device list.</summary>
public sealed class DeviceMappingsContainer : Frame
{
    public DeviceMappingsContainer(Stream stream) : base(stream)
    {
        Dioi = new Dioi(stream);
        Devices = new DevicesList(stream);
    }

    public Dioi Dioi { get; }
    public DevicesList Devices { get; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        Dioi.Write(writer);
        Devices.Write(writer);
        writer.EndFrame();
    }
}

/// <summary>A single big-endian int32 whose exact meaning is still unconfirmed (version/count marker).</summary>
public sealed class Dioi : Frame
{
    public Dioi(Stream stream) : base(stream)
    {
        Value = stream.ReadInt32BE();
    }

    public int Value { get; set; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteInt32BE(Value);
        writer.EndFrame();
    }
}

public sealed class DevicesList : Frame
{
    public DevicesList(Stream stream) : base(stream)
    {
        int count = stream.ReadInt32BE();
        List = new List<Device>(count);
        for (int i = 0; i < count; i++) List.Add(new Device(stream));
    }

    public List<Device> List { get; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteInt32BE(List.Count);
        foreach (var d in List) d.Write(writer);
        writer.EndFrame();
    }
}

/// <summary>One mapped device (e.g. "Generic MIDI"): a display name plus all of its mapping data.</summary>
public sealed class Device : Frame
{
    public Device(Stream stream) : base(stream)
    {
        Name = stream.ReadWideStringBE();
        Data = new DeviceData(stream);
    }

    public string Name { get; set; }
    public DeviceData Data { get; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteWideStringBE(Name);
        Data.Write(writer);
        writer.EndFrame();
    }
}

public sealed class DeviceData : Frame
{
    public DeviceData(Stream stream) : base(stream)
    {
        Target = new DeviceTargetInfo(stream);
        Version = new VersionInfo(stream);
        Comment = new MappingFileComment(stream);
        Ports = new DevicePorts(stream);
        MidiDefinitions = new MidiDefinitionsContainer(stream);
        Mappings = new MappingsContainer(stream);
        Trailer = new Dvst(stream);
    }

    public DeviceTargetInfo Target { get; }
    public VersionInfo Version { get; }
    public MappingFileComment Comment { get; }
    public DevicePorts Ports { get; }
    public MidiDefinitionsContainer MidiDefinitions { get; }
    public MappingsContainer Mappings { get; }

    /// <summary>
    /// Trailer frame of still-unconfirmed purpose (ivanz's notes show it
    /// sometimes carries an embedded XML blob, e.g. for the F1 controller's
    /// assigned-deck setting). Preserved opaquely, not yet interpreted.
    /// </summary>
    public Dvst Trailer { get; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        Target.Write(writer);
        Version.Write(writer);
        Comment.Write(writer);
        Ports.Write(writer);
        MidiDefinitions.Write(writer);
        Mappings.Write(writer);
        Trailer.Write(writer);
        writer.EndFrame();
    }
}

public sealed class DeviceTargetInfo : Frame
{
    public DeviceTargetInfo(Stream stream) : base(stream)
    {
        Target = (DeviceTarget)stream.ReadInt32BE();
    }

    public DeviceTarget Target { get; set; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteInt32BE((int)Target);
        writer.EndFrame();
    }
}

public sealed class VersionInfo : Frame
{
    public VersionInfo(Stream stream) : base(stream)
    {
        Version = stream.ReadWideStringBE();
        MappingFileRevision = stream.ReadInt32BE();
    }

    public string Version { get; set; }
    public int MappingFileRevision { get; set; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteWideStringBE(Version);
        writer.WriteInt32BE(MappingFileRevision);
        writer.EndFrame();
    }
}

public sealed class MappingFileComment : Frame
{
    public MappingFileComment(Stream stream) : base(stream)
    {
        Comment = stream.ReadWideStringBE();
    }

    public string Comment { get; set; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteWideStringBE(Comment);
        writer.EndFrame();
    }
}

public sealed class DevicePorts : Frame
{
    public DevicePorts(Stream stream) : base(stream)
    {
        InPortName = stream.ReadWideStringBE();
        OutPortName = stream.ReadWideStringBE();
    }

    public string InPortName { get; set; }
    public string OutPortName { get; set; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteWideStringBE(InPortName);
        writer.WriteWideStringBE(OutPortName);
        writer.EndFrame();
    }
}

/// <summary>Opaque trailer payload, preserved byte-for-byte (see <see cref="DeviceData.Trailer"/>).</summary>
public sealed class Dvst : Frame
{
    public Dvst(Stream stream) : base(stream)
    {
        Data = stream.ReadBytesExact(FrameSizeOnDisk!.Value);
    }

    public byte[] Data { get; set; }

    public override void Write(FrameWriter writer)
    {
        writer.BeginFrame(FrameId);
        writer.WriteBytes(Data);
        writer.EndFrame();
    }
}
