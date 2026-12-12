using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Scorecard.Application.Identity;
using Scorecard.Domain.Common;
using Scorecard.Domain.Identity;
using Testcontainers.PostgreSql;
using Xunit;

namespace Scorecard.Integration.Tests;

[Trait("Category", "Integration")]
public sealed class OAuthFlowIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("scorecard_oauth_test")
        .WithUsername("scorecard_test")
        .WithPassword("test_secret_password_99")
        .Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task OAuth_ExistingUser_LogsInToOwnOrg()
    {
        var stub = new StubOAuthProviderClient(
            configured: true,
            identity: new OAuthExternalIdentity(AuthProvider.Google, "google-sub-1", "selim@oauth-existing.com", "Selim"));

        await using var factory = CreateFactory(stub);
        using var setupClient = CreateClient(factory);
        using var reg = await setupClient.PostAsJsonAsync("/api/v1/auth/register", new
        {
            organizationName = "Mevcut Kurum",
            fullName = "Selim",
            email = "selim@oauth-existing.com",
            password = "Parola123"
        });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);

        using var oauthClient = CreateClient(factory);
        using var start = await oauthClient.GetAsync("/api/v1/auth/oauth/google/start");
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        var state = ExtractStateFromRedirect(start.Headers.Location!);

        using var callback = await oauthClient.GetAsync($"/api/v1/auth/oauth/google/callback?code=ok-code&state={Uri.EscapeDataString(state)}");
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.Equal("/", callback.Headers.Location!.OriginalString);

        using var meResp = await oauthClient.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);
        var me = await meResp.Content.ReadFromJsonAsync<AuthenticatedUserDto>();
        Assert.NotNull(me);
        Assert.Equal("Mevcut Kurum", me.OrganizationName);
        Assert.Equal(AuthProvider.Google, me.AuthProvider);
    }

    [Fact]
    public async Task OAuth_NewUser_CompletesOrgAndLogsInAsOwner()
    {
        var stub = new StubOAuthProviderClient(
            configured: true,
            identity: new OAuthExternalIdentity(AuthProvider.Microsoft, "ms-sub-42", "yeni@firma.com", "Ayşe Demir"));

        await using var factory = CreateFactory(stub);
        using var client = CreateClient(factory);

        using var start = await client.GetAsync("/api/v1/auth/oauth/microsoft/start");
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        var state = ExtractStateFromRedirect(start.Headers.Location!);

        using var callback = await client.GetAsync($"/api/v1/auth/oauth/microsoft/callback?code=ok-code&state={Uri.EscapeDataString(state)}");
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.Equal("/?oauth=complete-org", callback.Headers.Location!.OriginalString);

        using var pendingResp = await client.GetAsync("/api/v1/auth/oauth/pending");
        Assert.Equal(HttpStatusCode.OK, pendingResp.StatusCode);

        using var completeResp = await client.PostAsJsonAsync("/api/v1/auth/oauth/complete-registration", new
        {
            organizationName = "Yeni OAuth Kurumu",
            currency = "TRY",
            fiscalYearStartMonth = 1
        });
        Assert.Equal(HttpStatusCode.Created, completeResp.StatusCode);

        var created = await completeResp.Content.ReadFromJsonAsync<AuthenticatedUserDto>();
        Assert.NotNull(created);
        Assert.Equal("Yeni OAuth Kurumu", created.OrganizationName);
        Assert.Equal(UserRole.Owner, created.Role);
        Assert.Equal(AuthProvider.Microsoft, created.AuthProvider);

        using var meResp = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);
    }

    [Fact]
    public async Task OAuth_FailedOrUnconfigured_RedirectsWithSafeTurkishError()
    {
        var unconfiguredStub = new StubOAuthProviderClient(configured: false, identity: null);
        await using var factory = CreateFactory(unconfiguredStub);
        using var client = CreateClient(factory);

        using var start = await client.GetAsync("/api/v1/auth/oauth/google/start");
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        var location = Uri.UnescapeDataString(start.Headers.Location!.OriginalString);
        Assert.Contains("authError=", location, StringComparison.Ordinal);
        Assert.Contains("yapılandırılmamış", location, StringComparison.OrdinalIgnoreCase);

        using var cancelled = await client.GetAsync("/api/v1/auth/oauth/google/callback?error=access_denied");
        Assert.Equal(HttpStatusCode.Redirect, cancelled.StatusCode);
        var cancelLocation = Uri.UnescapeDataString(cancelled.Headers.Location!.OriginalString);
        Assert.Contains("iptal", cancelLocation, StringComparison.OrdinalIgnoreCase);
    }

    private WebApplicationFactory<Program> CreateFactory(IOAuthProviderClient stubClient) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = _postgres.GetConnectionString()
                });
            });
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IOAuthProviderClient>();
                services.AddSingleton(stubClient);
            });
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    private static string ExtractStateFromRedirect(Uri location)
    {
        var query = location.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in query)
        {
            var kv = part.Split('=', 2);
            if (kv.Length == 2 && kv[0] == "state")
            {
                return Uri.UnescapeDataString(kv[1]);
            }
        }

        throw new InvalidOperationException("State query parameter not found.");
    }

    private sealed class StubOAuthProviderClient(bool configured, OAuthExternalIdentity? identity) : IOAuthProviderClient
    {
        public bool IsConfigured(AuthProvider provider) => configured;

        public Result<string> BuildAuthorizationUrl(AuthProvider provider, string state, string redirectUri)
        {
            if (!configured)
            {
                return Result<string>.Failure(
                    ErrorCode.ProviderNotConfigured,
                    "Bu giriş yöntemi bu ortamda yapılandırılmamış.");
            }

            return Result<string>.Success($"https://stub-oauth.local/authorize?state={Uri.EscapeDataString(state)}");
        }

        public Task<Result<OAuthExternalIdentity>> ExchangeCodeAsync(
            AuthProvider provider,
            string code,
            string redirectUri,
            CancellationToken cancellationToken)
        {
            if (!configured || identity is null)
            {
                return Task.FromResult(Result<OAuthExternalIdentity>.Failure(
                    ErrorCode.Unauthorized,
                    "Dış kimlik doğrulama başarısız oldu."));
            }

            return Task.FromResult(Result<OAuthExternalIdentity>.Success(identity));
        }
    }
}
