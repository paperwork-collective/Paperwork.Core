using FluentAssertions;
using Paperwork.Generation;
using Xunit;

namespace Paperwork.Core.Tests;

/// <summary>
/// How $fields is put together: the template's values first, then the request's own on top,
/// and request fields the template doesn't declare are kept (the Viewer relies on this for
/// pw.show fields). Read back through the attached answers with every field included.
/// </summary>
public class FieldsTests
{
    private static object AllFields => new { include = true, fields = "all" };

    [Fact]
    public async Task Fields_01_RequestValueOverridesTemplateValue()
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout() },
            fields = new[] { Generate.Field("customer", "from the template", "Template,Viewer") },
            formData = AllFields
        }, new PaperworkRequestField { Id = "customer", Type = "string", Value = "from the request" });

        using var answers = PdfAttachments.FindAnswers(pdf);
        answers!.RootElement.GetProperty("fields").GetProperty("customer").GetString().Should().Be("from the request");
    }

    [Fact]
    public async Task Fields_02_TemplateValueKept_WhenRequestDoesNotSetIt()
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout() },
            fields = new[] { Generate.Field("customer", "from the template", "Template,Viewer") },
            formData = AllFields
        });

        using var answers = PdfAttachments.FindAnswers(pdf);
        answers!.RootElement.GetProperty("fields").GetProperty("customer").GetString().Should().Be("from the template");
    }

    [Fact]
    public async Task Fields_03_UndeclaredRequestField_IsKept()
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout() },
            fields = new[] { Generate.Field("customer", "Acme", "Template,Viewer") },
            formData = AllFields
        }, new PaperworkRequestField { Id = "extra", Type = "string", Value = "from the embedding page" });

        using var answers = PdfAttachments.FindAnswers(pdf);
        answers!.RootElement.GetProperty("fields").GetProperty("extra").GetString().Should().Be("from the embedding page");
    }

    [Theory]
    [InlineData("{{$fields.first}}")]
    [InlineData("{{$fields['first']}}")]
    public async Task Fields_04_DotAndIndexerAccess_BothBind(string title)
    {
        // One expression per title: two {{ }} in a <title> is read as a single expression by
        // the engine (reported to the Scryber Core Engine session, 30 Nov).
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout(title) },
            fields = new[] { Generate.Field("first", "One", "Template,Viewer") },
            formData = AllFields
        });

        using var answers = PdfAttachments.FindAnswers(pdf);
        answers!.RootElement.GetProperty("title").GetString().Should().Be("One",
            "$fields.x and $fields['x'] both bind, because $fields is one JSON object");
    }
}
