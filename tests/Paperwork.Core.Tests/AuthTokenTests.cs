using FluentAssertions;
using Paperwork.Generation;
using Paperwork.Generation.v1;
using Xunit;

namespace Paperwork.Core.Tests;

/// <summary>
/// WithAuthToken puts named tokens on the request, which the generator hands to the auth services
/// (e.g. the "Firebase" token for private assets). Blank tokens are left out and a repeated name
/// replaces the earlier token, because the generator keys them by name.
/// </summary>
public class AuthTokenTests
{
    private const string Html = "<!DOCTYPE html><html><head><title>Test</title></head><body><p>Test</p></body></html>";

    /// <summary>Keeps the request the builder sends, and returns an empty result.</summary>
    private sealed class CapturingFactory : IPaperworkFactory
    {
        public PaperworkRequest? Request { get; private set; }

        public event EventHandler<GenerationProgressArgs>? GenerationProgress { add { } remove { } }

        public Task<string> Generate(string content) => throw new NotSupportedException();

        public Task<PaperworkResult> Generate(PaperworkRequest request)
        {
            Request = request;
            return Task.FromResult(new PaperworkResult());
        }

        public void Dispose() { }
    }

    private static async Task<PaperworkRequest> Built(Action<IDocumentBuilder> configure)
    {
        var factory = new CapturingFactory();
        var builder = new DocumentBuilderV1(factory).WithLayout(Html);
        configure(builder);
        await builder.BuildAsync();
        return factory.Request!;
    }

    [Fact]
    public async Task Auth_01_TokenIsOnTheRequest()
    {
        var request = await Built(b => b.WithAuthToken("Firebase", "abc123"));

        request.AuthTokens.Should().ContainSingle();
        request.AuthTokens[0].Name.Should().Be("Firebase");
        request.AuthTokens[0].Token.Should().Be("abc123");
    }

    [Fact]
    public async Task Auth_02_BlankTokenAddsNothing()
    {
        var request = await Built(b => b.WithAuthToken("Firebase", null).WithAuthToken("Other", "  "));

        request.AuthTokens.Should().BeEmpty();
    }

    [Fact]
    public async Task Auth_03_SameNameReplacesTheEarlierToken()
    {
        var request = await Built(b => b.WithAuthToken("Firebase", "first").WithAuthToken("Firebase", "second"));

        request.AuthTokens.Should().ContainSingle().Which.Token.Should().Be("second");
    }

    [Fact]
    public async Task Auth_04_BlankTokenKeepsAnEarlierToken()
    {
        var request = await Built(b => b.WithAuthToken("Firebase", "first").WithAuthToken("Firebase", ""));

        request.AuthTokens.Should().ContainSingle().Which.Token.Should().Be("first");
    }

    [Fact]
    public async Task Auth_05_DifferentNamesAreAllKept()
    {
        var request = await Built(b => b.WithAuthToken("Firebase", "a").WithAuthToken("Other", "b"));

        request.AuthTokens.Select(t => t.Name).Should().BeEquivalentTo(new[] { "Firebase", "Other" });
    }

    [Fact]
    public void Auth_06_NameIsRequired()
    {
        var builder = new DocumentBuilderV1(new CapturingFactory());

        builder.Invoking(b => b.WithAuthToken("", "abc")).Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public async Task Auth_07_NoTokens_RequestHasAnEmptyList()
    {
        var request = await Built(b => { });

        request.AuthTokens.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public async Task Auth_08_RealGeneration_WithATokenStillBuilds()
    {
        var bytes = await new DocumentBuilderV1(Generate.Factory())
            .WithLayout(Html)
            .WithAuthToken("Firebase", "abc123")
            .BuildBytesAsync();

        bytes.Should().NotBeNullOrEmpty();
    }
}
