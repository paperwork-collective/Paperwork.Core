using FluentAssertions;
using Xunit;

namespace Paperwork.Core.Tests;

/// <summary>
/// List groups, inner lists, single groups and value lists: their values reach $fields as
/// JSON (an array of entry objects, an object, an array of values), bind by index and path,
/// and travel in the attached answers. Each bound value is read back through the document
/// title - one expression per title (see FieldsTests_04).
/// </summary>
public class ListFieldTests
{
    private static readonly object[] LineItems =
    {
        new { desc = "Hosting, Hall A", amount = 3240 },
        new { desc = "Power, Hall A", amount = 860 },
    };

    // A list group whose entries hold an inner list (a site and its readings).
    private static readonly object[] Sites =
    {
        new { site = "Dockside", readings = new object[] { new { value = "21.5" }, new { value = "22.1" } } },
        new { site = "Quay", readings = new object[] { new { value = "19.8" } } },
    };

    private static object InnerFields(params (string id, string modify)[] fields) =>
        fields.Select(f => (object)new { id = f.id, type = "string", modify = f.modify }).ToArray();

    private static async Task<string?> BoundTitle(string expression, params object[] fields)
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout(expression) },
            fields,
            formData = new { include = true, fields = "all" }
        });
        using var answers = PdfAttachments.FindAnswers(pdf);
        return answers!.RootElement.TryGetProperty("title", out var t) ? t.GetString() : null;
    }

    [Fact]
    public async Task ListFields_01_ListGroup_EntryBindsByIndex()
    {
        var title = await BoundTitle("{{$fields.items[1].desc}}",
            Generate.Field("items", LineItems, "list", "Template,Viewer"));

        title.Should().Be("Power, Hall A");
    }

    [Fact]
    public async Task ListFields_02_ListGroup_CountsItsEntries()
    {
        var title = await BoundTitle("{{count($fields.items)}}",
            Generate.Field("items", LineItems, "list", "Template,Viewer"));

        title.Should().Be("2");
    }

    [Fact]
    public async Task ListFields_03_InnerList_BindsThroughBothLevels()
    {
        var title = await BoundTitle("{{$fields.sites[0].readings[1].value}}",
            Generate.Field("sites", Sites, "list", "Template,Viewer"));

        title.Should().Be("22.1");
    }

    [Fact]
    public async Task ListFields_04_SingleGroup_BindsByPath()
    {
        var title = await BoundTitle("{{$fields.contact.name}}",
            Generate.Field("contact", new { name = "Sam Okafor", phone = "0151 496 0000" }, "single", "Template,Viewer"));

        title.Should().Be("Sam Okafor");
    }

    [Fact]
    public async Task ListFields_05_ValueList_BindsByIndex()
    {
        var title = await BoundTitle("{{$fields.tags[1]}}",
            Generate.Field("tags", new[] { "urgent", "finance", "q4" }, "valuelist", "Template,Viewer"));

        title.Should().Be("finance");
    }

    [Fact]
    public async Task ListFields_06_RequestList_ReplacesTheTemplateList()
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout("{{$fields.items[0].desc}}") },
            fields = new[] { Generate.Field("items", LineItems, "list", "Template,Viewer") },
            formData = new { include = true, fields = "all" }
        }, Generate.JsonField("items", new[] { new { desc = "From the request", amount = 1 } }, "list"));

        using var answers = PdfAttachments.FindAnswers(pdf);
        var root = answers!.RootElement;
        root.GetProperty("title").GetString().Should().Be("From the request");
        root.GetProperty("fields").GetProperty("items").GetArrayLength().Should().Be(1,
            "a list from the request replaces the template's entries, it doesn't add to them");
    }

    [Fact]
    public async Task ListFields_07_FormData_KeepsInnerListsWhole()
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout() },
            fields = new[] { Generate.Field("sites", Sites, "list", "Template,Viewer",
                InnerFields(("site", "Template,Viewer"), ("readings", "Template,Viewer"))) },
            formData = new { include = true }
        });

        using var answers = PdfAttachments.FindAnswers(pdf);
        var sites = answers!.RootElement.GetProperty("fields").GetProperty("sites");
        sites.GetArrayLength().Should().Be(2);
        sites[0].GetProperty("site").GetString().Should().Be("Dockside");
        sites[0].GetProperty("readings").GetArrayLength().Should().Be(2, "an inner list travels as an array, not flattened");
        sites[0].GetProperty("readings")[1].GetProperty("value").GetString().Should().Be("22.1");
        sites[1].GetProperty("readings").GetArrayLength().Should().Be(1);
    }

    [Fact]
    public async Task ListFields_08_FormData_DesignerOnlyListIsLeftOut()
    {
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout() },
            fields = new[]
            {
                Generate.Field("customer", "Acme", "Template,Viewer"),
                Generate.Field("rates", LineItems, "list", "Template"),
            },
            formData = new { include = true }
        });

        using var answers = PdfAttachments.FindAnswers(pdf);
        var fields = answers!.RootElement.GetProperty("fields");
        fields.TryGetProperty("customer", out _).Should().BeTrue();
        fields.TryGetProperty("rates", out _).Should().BeFalse("a list only the designer can change is not an answer");
    }

    [Fact]
    public async Task ListFields_09_FormData_ViewerListKeepsItsDesignerOnlyColumns()
    {
        // Current, accepted behaviour (as the writing desk): the filter works on top-level
        // fields, so a list the Viewer can fill in carries every column of its entries -
        // including one only the designer can set. If that should change, this test is
        // where the decision shows.
        var pdf = await Generate.FromConfig(new
        {
            layouts = new[] { Generate.Layout() },
            fields = new[] { Generate.Field("items", LineItems, "list", "Template,Viewer",
                InnerFields(("desc", "Template,Viewer"), ("amount", "Template"))) },
            formData = new { include = true }
        });

        using var answers = PdfAttachments.FindAnswers(pdf);
        var first = answers!.RootElement.GetProperty("fields").GetProperty("items")[0];
        first.GetProperty("desc").GetString().Should().Be("Hosting, Hall A");
        first.TryGetProperty("amount", out _).Should().BeTrue();
    }
}
