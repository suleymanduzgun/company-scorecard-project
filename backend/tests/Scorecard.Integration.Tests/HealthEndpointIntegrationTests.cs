using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;
using Xunit;

namespace Scorecard.Integration.Tests;

[Trait("Category", "Integration")]
public sealed class HealthEndpointIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("scorecard_test")
        .WithUsername("scorecard_test")
        .WithPassword("test_secret_password_99")
        .Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task GetHealth_WhenPostgresReachable_ReturnsOkWithDatabaseHealthy()
    {
        await using var factory = CreateFactory(_postgres.GetConnectionString());
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/health");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(body);
        Assert.Equal("ok", json.RootElement.GetProperty("status").GetString());
        Assert.Equal("ok", json.RootElement.GetProperty("database").GetString());
    }

    [Fact]
    public async Task GetHealth_WhenPostgresUnreachable_ReturnsServiceUnavailableWithoutSecrets()
    {
        const string badSecret = "SuperSecretLeakCheck123!";
        var unreachableConn = $"Host=127.0.0.1;Port=1;Database=nope;Username=nope;Password={badSecret}";

        await using var factory = CreateFactory(unreachableConn);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/v1/health");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.DoesNotContain(badSecret, body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Password", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Npgsql", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);

        using var json = JsonDocument.Parse(body);
        Assert.Equal(503, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("unhealthy", json.RootElement.GetProperty("service").GetString());
        Assert.Equal("unreachable", json.RootElement.GetProperty("database").GetString());
    }

    private static WebApplicationFactory<Program> CreateFactory(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = connectionString
                });
            });
        });
}
