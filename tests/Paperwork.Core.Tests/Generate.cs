using System.Text.Json;
using Paperwork.Generation;

namespace Paperwork.Core.Tests;

/// <summary>Generation helpers: a real factory with no remote access, and a published-template run.</summary>
internal static class Generate
{
    public static IPaperworkFactory Factory() => PaperworkFactory.Create(new HttpClient()).Build();

    /// <summary>
    /// Generates from a template config JSON, as the Viewer and CLI do with a published template,
    /// with the request's own fields on top.
    /// </summary>
    public static async Task<byte[]> FromConfig(object config, params PaperworkRequestField[] requestFields)
    {
        var request = new PaperworkRequest
        {
            Content = JsonSerializer.Serialize(config),
            Fields = requestFields.ToList()
        };
        var result = await Factory().Generate(request);
        if (!result.Success || result.Document?.Binary == null)
            throw new InvalidOperationException("Generation failed: " + result.Message + " " + result.Error);
        return result.Document.Binary;
    }

    /// <summary>A minimal HTML layout with an optional title expression.</summary>
    public static object Layout(string title = "Test document") => new
    {
        name = "main",
        type = "Content",
        content = "<!DOCTYPE html><html><head><title>" + title + "</title></head><body><p>Test</p></body></html>"
    };

    public static object Field(string id, string value, string modify) => new { id, value, type = "string", modify };

    /// <summary>A field with any value and type - a list group's entries, a single group's object, a value list's items.</summary>
    public static object Field(string id, object value, string type, string modify, params object[] innerFields) =>
        innerFields.Length == 0
            ? new { id, value, type, modify }
            : new { id, value, type, modify, options = new { fields = innerFields } };

    /// <summary>A request field whose value is JSON (as the Viewer sends a list or group).</summary>
    public static PaperworkRequestField JsonField(string id, object value, string type) =>
        new PaperworkRequestField { Id = id, Type = type, Value = JsonSerializer.SerializeToElement(value) };
}
