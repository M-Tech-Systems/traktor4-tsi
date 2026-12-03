using System.Text;

namespace Traktor4Tsi.Core.Io;

/// <summary>
/// Traktor's .tsi controller-mapping blob is a sequence of big-endian,
/// 4-byte-aligned primitives wrapped in 4-char-tag/length frames. .NET's
/// BinaryReader/Writer default to little-endian, so these helpers exist
/// to read/write the format faithfully without relying on BitConverter's
/// endianness (which varies by platform otherwise).
/// </summary>
public static class BigEndianStreamExtensions
{
    public static int ReadInt32BE(this Stream s)
    {
        Span<byte> buf = stackalloc byte[4];
        ReadExact(s, buf);
        return (buf[0] << 24) | (buf[1] << 16) | (buf[2] << 8) | buf[3];
    }

    public static float ReadFloatBE(this Stream s)
    {
        Span<byte> buf = stackalloc byte[4];
        ReadExact(s, buf);
        Span<byte> swapped = [buf[3], buf[2], buf[1], buf[0]];
        return BitConverter.ToSingle(swapped);
    }

    /// <summary>
    /// Observed as a 4-byte big-endian int (0/1) in the real file, consistent
    /// with this format's int32-everywhere convention (no sub-word packing
    /// seen anywhere else). Verified against real data by the round-trip test.
    /// </summary>
    public static bool ReadBoolBE(this Stream s) => s.ReadInt32BE() != 0;

    public static string ReadAscii(this Stream s, int length)
    {
        byte[] buf = new byte[length];
        ReadExact(s, buf);
        return Encoding.ASCII.GetString(buf);
    }

    /// <summary>
    /// Traktor's "wide string": Int32BE character count, followed by that
    /// many UTF-16 Big-Endian characters (verified: "Generic MIDI" -> count
    /// 12, then 0x0047 0x0065 0x006E ... i.e. high byte first per char).
    /// </summary>
    public static string ReadWideStringBE(this Stream s)
    {
        int charCount = s.ReadInt32BE();
        if (charCount == 0) return string.Empty;
        byte[] buf = new byte[charCount * 2];
        ReadExact(s, buf);
        return Encoding.BigEndianUnicode.GetString(buf);
    }

    public static byte[] ReadBytesExact(this Stream s, int length)
    {
        byte[] buf = new byte[length];
        ReadExact(s, buf);
        return buf;
    }

    public static void ReadExact(this Stream s, byte[] buf) => ReadExact(s, buf.AsSpan());

    private static void ReadExact(Stream s, Span<byte> buf)
    {
        int offset = 0;
        while (offset < buf.Length)
        {
            int n = s.Read(buf[offset..]);
            if (n == 0) throw new EndOfStreamException(
                $"Unexpected end of stream: wanted {buf.Length} bytes, got {offset}.");
            offset += n;
        }
    }
}

/// <summary>
/// Writes the same big-endian, length-prefixed-frame format back out.
/// BeginFrame/EndFrame write the 4-char tag immediately, reserve a 4-byte
/// length placeholder, and backpatch it once the frame's payload is known
/// -- mirroring how the format is clearly built (each frame carries its
/// own exact payload length).
/// </summary>
public sealed class FrameWriter
{
    private readonly MemoryStream _stream = new();
    private readonly Stack<long> _lengthPatchPositions = new();

    public byte[] ToArray() => _stream.ToArray();

    public void BeginFrame(string tag)
    {
        if (tag.Length != 4) throw new ArgumentException("Frame tag must be exactly 4 characters.", nameof(tag));
        WriteAscii(tag);
        _lengthPatchPositions.Push(_stream.Position);
        WriteInt32BE(0); // placeholder, backpatched in EndFrame
    }

    public void EndFrame()
    {
        long lengthFieldPos = _lengthPatchPositions.Pop();
        long payloadStart = lengthFieldPos + 4;
        long payloadEnd = _stream.Position;
        int length = checked((int)(payloadEnd - payloadStart));

        long resumeAt = _stream.Position;
        _stream.Position = lengthFieldPos;
        WriteInt32BE(length);
        _stream.Position = resumeAt;
    }

    public void WriteInt32BE(int v)
    {
        _stream.WriteByte((byte)(v >> 24));
        _stream.WriteByte((byte)(v >> 16));
        _stream.WriteByte((byte)(v >> 8));
        _stream.WriteByte((byte)v);
    }

    public void WriteFloatBE(float v)
    {
        Span<byte> le = stackalloc byte[4];
        BitConverter.TryWriteBytes(le, v);
        _stream.WriteByte(le[3]);
        _stream.WriteByte(le[2]);
        _stream.WriteByte(le[1]);
        _stream.WriteByte(le[0]);
    }

    public void WriteBoolBE(bool v) => WriteInt32BE(v ? 1 : 0);

    public void WriteAscii(string s)
    {
        foreach (char c in s) _stream.WriteByte((byte)c);
    }

    public void WriteWideStringBE(string s)
    {
        WriteInt32BE(s.Length);
        byte[] bytes = Encoding.BigEndianUnicode.GetBytes(s);
        _stream.Write(bytes);
    }

    public void WriteBytes(byte[] b) => _stream.Write(b);
}
