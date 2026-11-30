using FluentAssertions;
using Paperwork.Generation;
using Paperwork.Generation.v1;
using Xunit;

namespace Paperwork.Core.Tests;

/// <summary>
/// The promises Paperwork.Core makes about form data in the PDF (n49, n55): it is off unless
/// a template or the builder asks for it, a published template attaches only the fields
/// someone filling the form can change, and the recorded title is the bound one.
/// </summary>
public class FormDataTests
{
    [Fact]
    public async Task FormData_01_BuilderWithoutFormData_AttachesNothing()
    {
        var pdf = await Generate.Factory().NewDocument()
            .WithLayout("<!DOCTYPE html><html><head><title>Plain</title></head><body><p>Hello</p></body></html>")
            .WithField("customer", "Acme")
            .BuildBytesAsync();

        PdfAttachments.NamesAnswersFile(pdf).Should().BeFalse("form data is off unless asked for");
        PdfAttachments.HasEmbeddedFiles(pdf).Should().BeFalse();
        PdfAttachments.FindAnswers(pdf).Should().BeNull();
    }

    [Fact]
    public async Task FormData_02_ConfigWithoutFormData_AttachesNothing()
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout() },
            fields = new[] { Generate.Field("customer", "Acme", "Template,Viewer,Query") }
        });

        PdfAttachments.NamesAnswersFile(pdf).Should().BeFalse("a template with no formData section attaches nothing");
        PdfAttachments.FindAnswers(pdf).Should().BeNull();
    }

    [Fact]
    public async Task FormData_03_ConfigIncludeFalse_AttachesNothing()
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout() },
            fields = new[] { Generate.Field("customer", "Acme", "Template,Viewer") },
            formData = new { include = false }
        });

        PdfAttachments.NamesAnswersFile(pdf).Should().BeFalse();
    }

    [Fact]
    public async Task FormData_04_Filled_AttachesOnlyFieldsSomeoneCanChange()
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout() },
            fields = new[]
            {
                Generate.Field("filledIn", "by the viewer", "Template,Viewer"),
                Generate.Field("fromLink", "by the link", "Template,Query"),
                Generate.Field("internalRate", "0.42", "Template"),
            },
            formData = new { include = true }   // no "fields" - the safe default, "filled"
        });

        using var answers = PdfAttachments.FindAnswers(pdf);
        answers.Should().NotBeNull("the template asked for its answers to be attached");
        var root = answers!.RootElement;
        root.GetProperty("paperwork").GetString().Should().Be(TemplateFormData.PayloadVersion);
        root.GetProperty("fields_scope").GetString().Should().Be(TemplateFormData.FieldsFilledIn);

        var fields = root.GetProperty("fields");
        fields.TryGetProperty("filledIn", out _).Should().BeTrue();
        fields.TryGetProperty("fromLink", out _).Should().BeTrue();
        fields.TryGetProperty("internalRate", out _).Should().BeFalse("a designer-only value must never leave in the attachment");
    }

    [Fact]
    public async Task FormData_05_Filled_NothingFilledIn_AttachesNothing()
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout() },
            fields = new[] { Generate.Field("internalRate", "0.42", "Template") },
            formData = new { include = true, fields = "filled" }
        });

        PdfAttachments.FindAnswers(pdf).Should().BeNull("with nothing to fill in there are no answers - the designer's values must not be attached instead");
    }

    [Fact]
    public async Task FormData_06_BuilderWithFormData_AttachesEveryField()
    {
        var pdf = await Generate.Factory().NewDocument()
            .WithLayout("<!DOCTYPE html><html><head><title>Built</title></head><body><p>Hello</p></body></html>")
            .WithField("customer", "Acme")
            .WithField("reference", "INV-1")
            .WithFormData()
            .BuildBytesAsync();

        using var answers = PdfAttachments.FindAnswers(pdf);
        answers.Should().NotBeNull();
        var root = answers!.RootElement;
        root.GetProperty("fields_scope").GetString().Should().Be(TemplateFormData.FieldsAll,
            "a document built in code has no form - every value is the caller's own");
        root.GetProperty("fields").GetProperty("customer").GetString().Should().Be("Acme");
        root.GetProperty("fields").GetProperty("reference").GetString().Should().Be("INV-1");
        PdfAttachments.NamesAnswersFile(pdf).Should().BeTrue();
    }

    [Fact]
    public async Task FormData_07_Title_IsTheBoundTitle()
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout("Statement for {{$fields.customer}}") },
            fields = new[] { Generate.Field("customer", "Acme Ltd", "Template,Viewer") },
            formData = new { include = true }
        });

        using var answers = PdfAttachments.FindAnswers(pdf);
        answers!.RootElement.GetProperty("title").GetString().Should().Be("Statement for Acme Ltd",
            "the title is recorded after binding, not as the expression");
    }

    [Fact]
    public async Task FormData_08_Template_SourceAndVersionRecorded()
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout() },
            fields = new[] { Generate.Field("customer", "Acme", "Template,Viewer") },
            formData = new { include = true, source = "owner:statement", version = "1.2" }
        });

        using var answers = PdfAttachments.FindAnswers(pdf);
        var template = answers!.RootElement.GetProperty("template");
        template.GetProperty("source").GetString().Should().Be("owner:statement");
        template.GetProperty("version").GetString().Should().Be("1.2");
    }
}
