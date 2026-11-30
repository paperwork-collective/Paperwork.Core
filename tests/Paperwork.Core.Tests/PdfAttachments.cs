using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace Paperwork.Core.Tests;

/// <summary>
/// Reads the attached answers file back out of a generated PDF, the way any reader would
/// find it: by its contents (the "paperwork" key), not by its name. A stream may be written
/// as-is or Flate-compressed, so each is tried both ways. Only for unencrypted documents.
/// </summary>
internal static class PdfAttachments
{
    private static readonly Encoding Latin1 = Encoding.Latin1;

    /// <summary>True if the PDF names the answers file anywhere - in its file specification.</summary>
    public static bool NamesAnswersFile(byte[] pdf) =>
        Latin1.GetString(pdf).Contains(Paperwork.Generation.v1.TemplateFormData.DefaultFileName, StringComparison.Ordinal);

    /// <summary>True if the PDF has an embedded files name tree at all.</summary>
    public static bool HasEmbeddedFiles(byte[] pdf) =>
        Latin1.GetString(pdf).Contains("/EmbeddedFiles", StringComparison.Ordinal);

    /// <summary>The attached answers JSON, or null when there is none.</summary>
    public static JsonDocument? FindAnswers(byte[] pdf)
    {
        var text = Latin1.GetString(pdf);
        var pos = 0;
        while (true)
        {
            var start = text.IndexOf("stream", pos, StringComparison.Ordinal);
            if (start < 0) return null;
            // "endstream" also contains "stream" - skip it.
            if (start >= 3 && text.AsSpan(start - 3, 3).SequenceEqual("end"))
            {
                pos = start + 6;
                continue;
            }
            var dataStart = start + 6;
            if (dataStart < text.Length && text[dataStart] == '\r') dataStart++;
            if (dataStart < text.Length && text[dataStart] == '\n') dataStart++;
            var end = text.IndexOf("endstream", dataStart, StringComparison.Ordinal);
            if (end < 0) return null;

            var raw = new byte[end - dataStart];
            Array.Copy(pdf, dataStart, raw, 0, raw.Length);
            var json = TryJson(raw) ?? TryJson(Inflate(raw));
            if (json != null) return json;
            pos = end + 9;
        }
    }

    private static JsonDocument? TryJson(byte[]? data)
    {
        if (data == null || data.Length == 0) return null;
        var s = Encoding.UTF8.GetString(data).Trim();
        if (!s.StartsWith('{') || !s.Contains("\"paperwork\"")) return null;
        try { return JsonDocument.Parse(s); }
        catch (JsonException) { return null; }
    }

    private static byte[]? Inflate(byte[] data)
    {
        try
        {
            using var input = new MemoryStream(data);
            using var z = new ZLibStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            z.CopyTo(output);
            return output.ToArray();
        }
        catch (InvalidDataException) { return null; }
    }
}
