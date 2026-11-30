using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Paperwork.Generation;
using Xunit;

namespace Paperwork.Core.Tests;

/// <summary>
/// AddPaperwork registers a container that builds with validation on (issue #1: the auth
/// wrapper depended on every IPaperworkAuthService, itself included).
/// </summary>
public class SetupTests
{
    private static ServiceProvider Build() =>
        new ServiceCollection()
            .AddPaperwork(new ConfigurationBuilder().Build())
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

    [Fact]
    public void Setup_01_AddPaperwork_BuildsWithValidationOn()
    {
        var act = () => Build().Dispose();
        act.Should().NotThrow();
    }

    [Fact]
    public void Setup_02_AuthService_Resolves()
    {
        using var sp = Build();
        sp.GetRequiredService<IPaperworkAuthService>().Should().NotBeNull();
    }

    [Fact]
    public void Setup_03_Factory_ResolvesInAScope()
    {
        // The factory is scoped (one per request in a web app), so it comes from a scope.
        using var sp = Build();
        using var scope = sp.CreateScope();
        scope.ServiceProvider.GetRequiredService<IPaperworkFactory>().Should().NotBeNull();
    }
}
