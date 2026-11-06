using NetArchTest.Rules;
using UTech.Application.Authorization;
using UTech.Domain.Common;
using UTech.Infrastructure.Persistence;

namespace UTech.Architecture.Tests;

public sealed class ArchitectureRulesTests
{
    [Fact]
    public void Domain_DoesNotDependOnInfrastructureOrDesktop()
    {
        var result = Types.InAssembly(typeof(Money).Assembly)
            .ShouldNot()
            .HaveDependencyOn("UTech.Infrastructure")
            .And()
            .HaveDependencyOn("System.Windows")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Application_DoesNotDependOnInfrastructureOrDesktop()
    {
        var result = Types.InAssembly(typeof(AuthorizationService).Assembly)
            .ShouldNot()
            .HaveDependencyOn("UTech.Infrastructure")
            .And()
            .HaveDependencyOn("System.Windows")
            .And()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Infrastructure_DoesNotDependOnDesktop()
    {
        var result = Types.InAssembly(typeof(UTechDbContext).Assembly)
            .ShouldNot()
            .HaveDependencyOn("UTech.Desktop")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }
}
