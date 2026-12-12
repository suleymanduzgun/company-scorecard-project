using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Scorecard.Api.Security;
using Scorecard.Application.Identity;
using Testcontainers.PostgreSql;
using Xunit;

namespace Scorecard.Integration.Tests;

[Trait("Category", "Integration")]
public sealed class AuthAndTenancyIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("scorecard_auth_test")
        .WithUsername("scorecard_test")
        .WithPassword("test_secret_password_99")
        .Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task Register_ValidInput_SetsHttpOnlyCookieAndCreatesOrg()
    {
        await using var factory = CreateFactory();
        using var client = CreateCookieClient(factory);

        using var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            organizationName = "Boreas Mühendislik",
            fullName = "Selim Boreas",
            email = "Selim@Boreas.com.tr",
            password = "Parola123"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var setCookies = response.Headers.GetValues("Set-Cookie").ToArray();
        Assert.Contains(setCookies, c =>
            c.Contains($"{AuthCookieHelper.SessionCookieName}=", StringComparison.Ordinal) &&
            c.Contains("httponly", StringComparison.OrdinalIgnoreCase));

        var rawJson = await response.Content.ReadAsStringAsync();
        using (var doc = JsonDocument.Parse(rawJson))
        {
            Assert.Equal(JsonValueKind.String, doc.RootElement.GetProperty("role").ValueKind);
            Assert.Equal("Owner", doc.RootElement.GetProperty("role").GetString());
            Assert.Equal("Local", doc.RootElement.GetProperty("authProvider").GetString());
        }

        var payload = JsonSerializer.Deserialize<AuthenticatedUserDto>(
            rawJson,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(payload);
        Assert.Equal("Boreas Mühendislik", payload.OrganizationName);
        Assert.Equal("TRY", payload.Currency);
        Assert.Equal(1, payload.FiscalYearStartMonth);
        Assert.Equal("selim@boreas.com.tr", payload.Email);
    }

    [Fact]
    public async Task LoginAndLogout_Lifecycle_ProtectsEndpointsWith401()
    {
        await using var factory = CreateFactory();
        using var anonClient = CreateCookieClient(factory);

        using var unauthMe = await anonClient.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthMe.StatusCode);

        using var unauthOrg = await anonClient.GetAsync("/api/v1/organization");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthOrg.StatusCode);

        using var reg = await anonClient.PostAsJsonAsync("/api/v1/auth/register", new
        {
            organizationName = "Kuzey Enerji",
            fullName = "Ali Yılmaz",
            email = "ali@kuzey.com",
            password = "Parola123"
        });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);

        using var client = CreateCookieClient(factory);
        using var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "ALI@kuzey.com",
            password = "Parola123"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var csrf = ExtractCookieValue(login, AuthCookieHelper.CsrfCookieName);

        using var meAfterLogin = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, meAfterLogin.StatusCode);

        using var logoutReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        logoutReq.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrf);
        using var logout = await client.SendAsync(logoutReq);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        using var meAfterLogout = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meAfterLogout.StatusCode);
    }

    [Fact]
    public async Task Owner_CanAddUserAndUpdateRole()
    {
        await using var factory = CreateFactory();
        using var ownerClient = CreateCookieClient(factory);

        using var reg = await ownerClient.PostAsJsonAsync("/api/v1/auth/register", new
        {
            organizationName = "Atlas Tekstil",
            fullName = "Ece Kaya",
            email = "ece@atlas.com",
            password = "Parola123"
        });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var csrf = ExtractCookieValue(reg, AuthCookieHelper.CsrfCookieName);

        using var addReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/users")
        {
            Content = JsonContent.Create(new
            {
                fullName = "Murat Demir",
                email = "murat@atlas.com",
                role = "Sales",
                password = "Parola123"
            })
        };
        addReq.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrf);
        using var addResp = await ownerClient.SendAsync(addReq);
        Assert.Equal(HttpStatusCode.Created, addResp.StatusCode);

        var added = await addResp.Content.ReadFromJsonAsync<OrganizationUserDto>();
        Assert.NotNull(added);
        Assert.Equal("Satış", added.RoleDisplayName);

        using var patchReq = new HttpRequestMessage(HttpMethod.Patch, $"/api/v1/users/{added.Id}/role")
        {
            Content = JsonContent.Create(new { role = "Finance" })
        };
        patchReq.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrf);
        using var patchResp = await ownerClient.SendAsync(patchReq);
        Assert.Equal(HttpStatusCode.OK, patchResp.StatusCode);

        var updated = await patchResp.Content.ReadFromJsonAsync<OrganizationUserDto>();
        Assert.NotNull(updated);
        Assert.Equal("Finans", updated.RoleDisplayName);
    }

    [Fact]
    public async Task ViewerAndNonOwnerRoles_ForbiddenOnProtectedActions_Returns403()
    {
        await using var factory = CreateFactory();
        using var ownerClient = CreateCookieClient(factory);

        using var reg = await ownerClient.PostAsJsonAsync("/api/v1/auth/register", new
        {
            organizationName = "Vega Lojistik",
            fullName = "Selim",
            email = "selim@vega.com",
            password = "Parola123"
        });
        var ownerCsrf = ExtractCookieValue(reg, AuthCookieHelper.CsrfCookieName);

        var createdUsers = new List<OrganizationUserDto>();
        foreach (var (email, role) in new[]
        {
            ("satis@vega.com", "Sales"),
            ("finans@vega.com", "Finance"),
            ("izle@vega.com", "Viewer")
        })
        {
            using var addReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/users")
            {
                Content = JsonContent.Create(new { fullName = role, email, role, password = "Parola123" })
            };
            addReq.Headers.Add(AuthCookieHelper.CsrfHeaderName, ownerCsrf);
            using var resp = await ownerClient.SendAsync(addReq);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            createdUsers.Add((await resp.Content.ReadFromJsonAsync<OrganizationUserDto>())!);
        }

        var targetUserId = createdUsers[0].Id;

        foreach (var email in new[] { "satis@vega.com", "finans@vega.com", "izle@vega.com" })
        {
            using var client = CreateCookieClient(factory);
            using var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = "Parola123" });
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            var csrf = ExtractCookieValue(login, AuthCookieHelper.CsrfCookieName);

            using var orgResp = await client.GetAsync("/api/v1/organization");
            Assert.Equal(HttpStatusCode.Forbidden, orgResp.StatusCode);

            using var listResp = await client.GetAsync("/api/v1/users");
            Assert.Equal(HttpStatusCode.Forbidden, listResp.StatusCode);

            using var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/users")
            {
                Content = JsonContent.Create(new
                {
                    fullName = "Yasak",
                    email = $"yasak-{Guid.NewGuid():N}@vega.com",
                    role = "Viewer",
                    password = "Parola123"
                })
            };
            createReq.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrf);
            using var createResp = await client.SendAsync(createReq);
            Assert.Equal(HttpStatusCode.Forbidden, createResp.StatusCode);

            using var patchReq = new HttpRequestMessage(HttpMethod.Patch, $"/api/v1/users/{targetUserId}/role")
            {
                Content = JsonContent.Create(new { role = "Viewer" })
            };
            patchReq.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrf);
            using var patchResp = await client.SendAsync(patchReq);
            Assert.Equal(HttpStatusCode.Forbidden, patchResp.StatusCode);
        }
    }

    [Fact]
    public async Task CrossTenantAccess_OwnerFromOrgA_CannotReadOrModifyOrgB_Returns404()
    {
        await using var factory = CreateFactory();

        using var orgAClient = CreateCookieClient(factory);
        using var regA = await orgAClient.PostAsJsonAsync("/api/v1/auth/register", new
        {
            organizationName = "Kurum A",
            fullName = "Sahip A",
            email = "sahip-a@kuruma.com",
            password = "Parola123"
        });
        Assert.Equal(HttpStatusCode.Created, regA.StatusCode);
        var csrfA = ExtractCookieValue(regA, AuthCookieHelper.CsrfCookieName);

        using var orgBClient = CreateCookieClient(factory);
        using var regB = await orgBClient.PostAsJsonAsync("/api/v1/auth/register", new
        {
            organizationName = "Kurum B",
            fullName = "Sahip B",
            email = "sahip-b@kurumb.com",
            password = "Parola123"
        });
        Assert.Equal(HttpStatusCode.Created, regB.StatusCode);
        var ownerB = await regB.Content.ReadFromJsonAsync<AuthenticatedUserDto>();
        Assert.NotNull(ownerB);

        // Org A owner lists users -> must NOT see Org B owner
        var orgAUsers = await orgAClient.GetFromJsonAsync<OrganizationUserDto[]>("/api/v1/users");
        Assert.NotNull(orgAUsers);
        Assert.Single(orgAUsers);
        Assert.DoesNotContain(orgAUsers, u => u.Id == ownerB.UserId);

        // Org A owner reads Org B user by ID -> 404 (not 403, no existence leak)
        using var readCross = await orgAClient.GetAsync($"/api/v1/users/{ownerB.UserId}");
        Assert.Equal(HttpStatusCode.NotFound, readCross.StatusCode);

        // Org A owner attempts to modify Org B user's role -> 404
        using var patchCross = new HttpRequestMessage(HttpMethod.Patch, $"/api/v1/users/{ownerB.UserId}/role")
        {
            Content = JsonContent.Create(new { role = "Viewer" })
        };
        patchCross.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrfA);
        using var patchResp = await orgAClient.SendAsync(patchCross);
        Assert.Equal(HttpStatusCode.NotFound, patchResp.StatusCode);

        // Confirm Org B user is untouched
        using var orgBMe = await orgBClient.GetAsync("/api/v1/auth/me");
        var meJson = JsonDocument.Parse(await orgBMe.Content.ReadAsStringAsync());
        Assert.Equal("Sahip", meJson.RootElement.GetProperty("roleDisplayName").GetString());
    }

    private WebApplicationFactory<Program> CreateFactory() =>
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
        });

    private static HttpClient CreateCookieClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    internal static string ExtractCookieValue(HttpResponseMessage response, string cookieName)
    {
        foreach (var header in response.Headers.GetValues("Set-Cookie"))
        {
            var prefix = $"{cookieName}=";
            if (header.StartsWith(prefix, StringComparison.Ordinal))
            {
                var rest = header[prefix.Length..];
                var end = rest.IndexOf(';');
                return Uri.UnescapeDataString(end >= 0 ? rest[..end] : rest);
            }
        }

        throw new InvalidOperationException($"Cookie '{cookieName}' not found.");
    }
}
