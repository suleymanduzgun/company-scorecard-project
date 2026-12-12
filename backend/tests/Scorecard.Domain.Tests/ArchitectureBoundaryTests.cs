using Scorecard.Application.Health;
using Scorecard.Domain.Health;
using Xunit;

namespace Scorecard.Domain.Tests;

public sealed class ArchitectureBoundaryTests
{
    private static readonly string[] ForbiddenDomainPrefixes =
    [
        "Scorecard.Application",
        "Scorecard.Infrastructure",
        "Scorecard.Api",
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Npgsql",
        "ClosedXML"
    ];

    private static readonly string[] ForbiddenApplicationPrefixes =
    [
        "Scorecard.Infrastructure",
        "Scorecard.Api",
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Npgsql"
    ];

    [Fact]
    public void Domain_ShouldNotReference_UpperLayersOrFrameworks()
    {
        var referencedAssemblies = typeof(HealthStatus).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToArray();

        foreach (var forbidden in ForbiddenDomainPrefixes)
        {
            Assert.DoesNotContain(
                referencedAssemblies,
                name => name.StartsWith(forbidden, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Application_ShouldNotReference_InfrastructureOrApi()
    {
        var referencedAssemblies = typeof(GetHealthHandler).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToArray();

        foreach (var forbidden in ForbiddenApplicationPrefixes)
        {
            Assert.DoesNotContain(
                referencedAssemblies,
                name => name.StartsWith(forbidden, StringComparison.OrdinalIgnoreCase));
        }
    }
}
