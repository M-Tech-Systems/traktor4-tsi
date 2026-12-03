using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using System.Xml.XPath;
using Traktor4Tsi.Core.Format;
using Traktor4Tsi.Core.Io;

namespace Traktor4Tsi.Core;

/// <summary>
/// A Traktor .tsi settings file. The outer file is plain, readable XML
/// (&lt;NIXML&gt;&lt;TraktorSettings&gt;&lt;Entry Name="..." Value="..."/&gt;...)
/// -- confirmed unchanged between Traktor 2.x/2014 docs and real Traktor
/// Pro 4.5.1 files (same XPath, same approach). The actual controller
/// mapping data lives base64-encoded inside one specific Entry's Value
/// attribute, as the binary chunk format implemented under Format/.
/// </summary>
public sealed class TsiDocument
{
    private const string ControllerEntryXPath = "/NIXML/TraktorSettings/Entry[@Name='DeviceIO.Config.Controller']";

    private readonly string _rawXml;

    private TsiDocument(string rawXml, DeviceMappingsContainer mappings)
    {
        _rawXml = rawXml;
        Mappings = mappings;
    }

    public DeviceMappingsContainer Mappings { get; }

    public static TsiDocument LoadFile(string path) => Load(File.ReadAllText(path, Encoding.UTF8));

    public static TsiDocument Load(string rawXml)
    {
        XDocument doc = XDocument.Parse(rawXml);
        XElement? entry = doc.XPathSelectElement(ControllerEntryXPath);
        if (entry is null)
            throw new InvalidDataException(
                "No DeviceIO.Config.Controller entry found -- this file has no controller mapping data.");

        string base64 = entry.Attribute("Value")?.Value
            ?? throw new InvalidDataException("DeviceIO.Config.Controller entry has no Value attribute.");

        byte[] decoded = Convert.FromBase64String(base64);
        using var ms = new MemoryStream(decoded);
        var mappings = new DeviceMappingsContainer(ms);

        if (ms.Position != ms.Length)
        {
            throw new InvalidDataException(
                $"Parsed the controller blob but {ms.Length - ms.Position} trailing byte(s) were left " +
                "unconsumed -- the schema doesn't fully describe this file yet.");
        }

        return new TsiDocument(rawXml, mappings);
    }

    /// <summary>
    /// Re-serializes <see cref="Mappings"/> and re-injects it into the
    /// original XML text in place of the old base64 blob, leaving every
    /// other byte of the file untouched -- same approach ivanz's TsiFile
    /// used (regex substitution on the one Entry), reimplemented clean-room.
    /// </summary>
    public string ToXml()
    {
        var writer = new FrameWriter();
        Mappings.Write(writer);
        string newBase64 = Convert.ToBase64String(writer.ToArray());

        string pattern = "<Entry Name=\"DeviceIO\\.Config\\.Controller\"(.*?)Value=\"[^\"]*\"";
        string replacement = $"<Entry Name=\"DeviceIO.Config.Controller\"$1Value=\"{newBase64}\"";
        string result = Regex.Replace(_rawXml, pattern, replacement, RegexOptions.Singleline);

        return result;
    }

    public void Save(string path) => File.WriteAllText(path, ToXml(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
}
