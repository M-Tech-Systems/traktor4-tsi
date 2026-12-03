using Traktor4Tsi.Core.Io;

namespace Traktor4Tsi.Core.Format;

/// <summary>
/// Base for every chunk in the format: a 4-character ASCII tag, a 4-byte
/// big-endian length, then exactly that many bytes of payload. The length
/// is read but not used to bound parsing here -- each concrete frame knows
/// its own fixed layout, matching how Traktor's own serializer clearly
/// works. The round-trip test is what actually proves this length field
/// is handled correctly (re-written length must exactly match original).
/// </summary>
public abstract class Frame
{
    protected const int FrameIdLength = 4;

    protected Frame(Stream stream)
    {
        FrameId = stream.ReadAscii(FrameIdLength);
        FrameSizeOnDisk = stream.ReadInt32BE();
    }

    protected Frame(string id)
    {
        if (string.IsNullOrEmpty(id) || id.Length != FrameIdLength)
            throw new ArgumentException("id must be exactly 4 characters.", nameof(id));
        FrameId = id;
    }

    public string FrameId { get; protected set; }

    protected int? FrameSizeOnDisk { get; }

    public abstract void Write(FrameWriter writer);
}
