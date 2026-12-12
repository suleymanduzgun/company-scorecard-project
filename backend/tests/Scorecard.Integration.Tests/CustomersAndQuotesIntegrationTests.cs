using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Scorecard.Api.Security;
using Scorecard.Application.Customers;
using Scorecard.Application.Quotes;
using Scorecard.Domain.Quotes;
using Scorecard.Infrastructure.Persistence;
using Testcontainers.PostgreSql;
using Xunit;

namespace Scorecard.Integration.Tests;

[Trait("Category", "Integration")]
public sealed class CustomersAndQuotesIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("scorecard_quotes_test")
        .WithUsername("scorecard_test")
        .WithPassword("test_secret_password_99")
        .Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task Customer_Crud_WorksForOwnerAndSales()
    {
        await using var factory = CreateFactory();
        var (client, csrf) = await RegisterAndSignInAsync(factory, "Kurum 1", "sahip1@k1.com");

        var created = await PostWithCsrfAsync<CustomerDto>(client, csrf, "/api/v1/customers", new
        {
            name = "Vega Lojistik",
            contactInfo = "info@vega.com",
            tags = new[] { "VIP", "Lojistik" }
        }, HttpStatusCode.Created);

        Assert.Equal("Vega Lojistik", created.Name);
        Assert.Equal(2, created.Tags.Length);

        var updated = await PutWithCsrfAsync<CustomerDto>(client, csrf, $"/api/v1/customers/{created.Id}", new
        {
            name = "Vega Lojistik A.Ş.",
            contactInfo = "satis@vega.com",
            tags = new[] { "VIP" }
        }, HttpStatusCode.OK);

        Assert.Equal("Vega Lojistik A.Ş.", updated.Name);
        Assert.Single(updated.Tags);

        var list = await client.GetFromJsonAsync<CustomerDto[]>("/api/v1/customers");
        Assert.NotNull(list);
        Assert.Single(list);
    }

    [Fact]
    public async Task Quote_Create_AssignsSequentialNumberAndLogsEvent()
    {
        await using var factory = CreateFactory();
        var (client, csrf) = await RegisterAndSignInAsync(factory, "Kurum 2", "sahip2@k2.com");
        var customer = await PostWithCsrfAsync<CustomerDto>(client, csrf, "/api/v1/customers", new { name = "Kuzey Enerji" }, HttpStatusCode.Created);

        var q1 = await PostWithCsrfAsync<QuoteDto>(client, csrf, "/api/v1/quotes", new
        {
            customerId = customer.Id,
            title = "Bakım Sözleşmesi",
            amount = 480000m,
            scopeNote = "12 ay bakım"
        }, HttpStatusCode.Created);

        var q2 = await PostWithCsrfAsync<QuoteDto>(client, csrf, "/api/v1/quotes", new
        {
            customerId = customer.Id,
            title = "Ek Modül",
            amount = 120000m
        }, HttpStatusCode.Created);

        Assert.EndsWith("-001", q1.QuoteNumber, StringComparison.Ordinal);
        Assert.EndsWith("-002", q2.QuoteNumber, StringComparison.Ordinal);
        Assert.Equal(QuoteStatus.Draft, q1.Status);
        Assert.Equal("R0", q1.CurrentRevisionLabel);
        Assert.Single(q1.Revisions);

        // Verify EventLog rows persisted in PostgreSQL & append-only guard blocks mutations
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ScorecardDbContext>();
        var persistedEvents = await db.EventLogs.IgnoreQueryFilters()
            .Where(e => e.EntityId == q1.Id || e.EntityId == q2.Id)
            .ToListAsync();
        Assert.Equal(2, persistedEvents.Count);

        db.EventLogs.Remove(persistedEvents[0]);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        db.Entry(persistedEvents[0]).State = EntityState.Unchanged;

        var persistedRevision = await db.QuoteRevisions.IgnoreQueryFilters().FirstAsync(r => r.QuoteId == q1.Id);
        db.QuoteRevisions.Remove(persistedRevision);
        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task Quote_AddRevision_PreservesHistoryAndBlocksClosedWith409()
    {
        await using var factory = CreateFactory();
        var (client, csrf) = await RegisterAndSignInAsync(factory, "Kurum 3", "sahip3@k3.com");
        var customer = await PostWithCsrfAsync<CustomerDto>(client, csrf, "/api/v1/customers", new { name = "Doruk Gıda" }, HttpStatusCode.Created);
        var quote = await PostWithCsrfAsync<QuoteDto>(client, csrf, "/api/v1/quotes", new
        {
            customerId = customer.Id,
            title = "Hat Modernizasyonu",
            amount = 720000m,
            scopeNote = "İlk teklif"
        }, HttpStatusCode.Created);

        var revised = await PostWithCsrfAsync<QuoteDto>(client, csrf, $"/api/v1/quotes/{quote.Id}/revisions", new
        {
            amount = 650000m,
            scopeNote = "Revize kapsam"
        }, HttpStatusCode.OK);

        Assert.Equal(QuoteStatus.InRevision, revised.Status);
        Assert.Equal("R1", revised.CurrentRevisionLabel);
        Assert.Equal(650000m, revised.CurrentAmount);
        Assert.Equal(2, revised.Revisions.Count);
        Assert.Equal(720000m, revised.Revisions[0].Amount);
        Assert.Equal(650000m, revised.Revisions[1].Amount);

        await PostWithCsrfAsync<QuoteDto>(client, csrf, $"/api/v1/quotes/{quote.Id}/status", new { targetStatus = "Won" }, HttpStatusCode.OK);

        using var blockedReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/quotes/{quote.Id}/revisions")
        {
            Content = JsonContent.Create(new { amount = 600000m, scopeNote = "Geç" })
        };
        blockedReq.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrf);
        using var blockedResp = await client.SendAsync(blockedReq);
        Assert.Equal(HttpStatusCode.Conflict, blockedResp.StatusCode);
    }

    [Fact]
    public async Task Quote_StatusTransitions_WorkAndLogEvents()
    {
        await using var factory = CreateFactory();
        var (client, csrf) = await RegisterAndSignInAsync(factory, "Kurum 4", "sahip4@k4.com");
        var customer = await PostWithCsrfAsync<CustomerDto>(client, csrf, "/api/v1/customers", new { name = "Liman İşletmesi" }, HttpStatusCode.Created);
        var quote = await PostWithCsrfAsync<QuoteDto>(client, csrf, "/api/v1/quotes", new
        {
            customerId = customer.Id,
            title = "Kontrol Paneli",
            amount = 285000m
        }, HttpStatusCode.Created);

        var sent = await PostWithCsrfAsync<QuoteDto>(client, csrf, $"/api/v1/quotes/{quote.Id}/status", new { targetStatus = "Sent" }, HttpStatusCode.OK);
        Assert.Equal(QuoteStatus.Sent, sent.Status);

        var won = await PostWithCsrfAsync<QuoteDto>(client, csrf, $"/api/v1/quotes/{quote.Id}/status", new { targetStatus = "Won" }, HttpStatusCode.OK);
        Assert.Equal(QuoteStatus.Won, won.Status);
        Assert.NotNull(won.ClosedAtUtc);
    }

    [Fact]
    public async Task Quote_MarkLost_WithoutReasonReturns400()
    {
        await using var factory = CreateFactory();
        var (client, csrf) = await RegisterAndSignInAsync(factory, "Kurum 5", "sahip5@k5.com");
        var customer = await PostWithCsrfAsync<CustomerDto>(client, csrf, "/api/v1/customers", new { name = "Atlas Tekstil" }, HttpStatusCode.Created);
        var quote = await PostWithCsrfAsync<QuoteDto>(client, csrf, "/api/v1/quotes", new
        {
            customerId = customer.Id,
            title = "Enerji İzleme",
            amount = 340000m
        }, HttpStatusCode.Created);

        await PostWithCsrfAsync<QuoteDto>(client, csrf, $"/api/v1/quotes/{quote.Id}/status", new { targetStatus = "Sent" }, HttpStatusCode.OK);

        using var badReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/quotes/{quote.Id}/status")
        {
            Content = JsonContent.Create(new { targetStatus = "Lost" })
        };
        badReq.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrf);
        using var badResp = await client.SendAsync(badReq);
        Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);

        var lost = await PostWithCsrfAsync<QuoteDto>(client, csrf, $"/api/v1/quotes/{quote.Id}/status", new
        {
            targetStatus = "Lost",
            lossReason = "Price"
        }, HttpStatusCode.OK);
        Assert.Equal(QuoteStatus.Lost, lost.Status);
        Assert.Equal(LossReason.Price, lost.LossReason);
    }

    [Fact]
    public async Task PipelineSummary_ReturnsExactDecimalTotalsAndStringEnums()
    {
        await using var factory = CreateFactory();
        var (client, csrf) = await RegisterAndSignInAsync(factory, "Kurum 6", "sahip6@k6.com");
        var customer = await PostWithCsrfAsync<CustomerDto>(client, csrf, "/api/v1/customers", new { name = "Meridyen Tarım" }, HttpStatusCode.Created);

        await PostWithCsrfAsync<QuoteDto>(client, csrf, "/api/v1/quotes", new
        {
            customerId = customer.Id,
            title = "Saha Veri",
            amount = 260000.50m
        }, HttpStatusCode.Created);

        var raw = await client.GetStringAsync("/api/v1/quotes?status=all");
        using var doc = JsonDocument.Parse(raw);
        var firstQuote = doc.RootElement.GetProperty("quotes")[0];
        Assert.Equal(JsonValueKind.String, firstQuote.GetProperty("status").ValueKind);
        Assert.Equal("Draft", firstQuote.GetProperty("status").GetString());
        Assert.Equal(260000.50m, doc.RootElement.GetProperty("summary").GetProperty("openTotalAmount").GetDecimal());
    }

    [Fact]
    public async Task FinanceAndViewer_CanReadPipeline_ButCannotWrite_Returns403()
    {
        await using var factory = CreateFactory();
        var (ownerClient, ownerCsrf) = await RegisterAndSignInAsync(factory, "Kurum 7", "sahip7@k7.com");
        var customer = await PostWithCsrfAsync<CustomerDto>(ownerClient, ownerCsrf, "/api/v1/customers", new { name = "Müşteri 7" }, HttpStatusCode.Created);

        foreach (var (email, role) in new[] { ("finans7@k7.com", "Finance"), ("izle7@k7.com", "Viewer") })
        {
            using var addUser = new HttpRequestMessage(HttpMethod.Post, "/api/v1/users")
            {
                Content = JsonContent.Create(new { fullName = role, email, role, password = "Parola123" })
            };
            addUser.Headers.Add(AuthCookieHelper.CsrfHeaderName, ownerCsrf);
            using var addResp = await ownerClient.SendAsync(addUser);
            Assert.Equal(HttpStatusCode.Created, addResp.StatusCode);

            using var client = CreateCookieClient(factory);
            using var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = "Parola123" });
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            var csrf = AuthAndTenancyIntegrationTests.ExtractCookieValue(login, AuthCookieHelper.CsrfCookieName);

            using var readQuotes = await client.GetAsync("/api/v1/quotes");
            Assert.Equal(HttpStatusCode.OK, readQuotes.StatusCode);

            using var readCustomers = await client.GetAsync("/api/v1/customers");
            Assert.Equal(HttpStatusCode.OK, readCustomers.StatusCode);

            using var createCust = new HttpRequestMessage(HttpMethod.Post, "/api/v1/customers")
            {
                Content = JsonContent.Create(new { name = "Yasak Müşteri" })
            };
            createCust.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrf);
            using var createCustResp = await client.SendAsync(createCust);
            Assert.Equal(HttpStatusCode.Forbidden, createCustResp.StatusCode);

            using var createQuote = new HttpRequestMessage(HttpMethod.Post, "/api/v1/quotes")
            {
                Content = JsonContent.Create(new { customerId = customer.Id, title = "Yasak", amount = 1000m })
            };
            createQuote.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrf);
            using var createQuoteResp = await client.SendAsync(createQuote);
            Assert.Equal(HttpStatusCode.Forbidden, createQuoteResp.StatusCode);
        }
    }

    [Fact]
    public async Task CrossTenant_CustomersQuotesAndRevisions_IsolatedWith404()
    {
        await using var factory = CreateFactory();
        var (clientA, csrfA) = await RegisterAndSignInAsync(factory, "Kurum A", "a@kuruma.com");
        var (clientB, csrfB) = await RegisterAndSignInAsync(factory, "Kurum B", "b@kurumb.com");

        var customerB = await PostWithCsrfAsync<CustomerDto>(clientB, csrfB, "/api/v1/customers", new { name = "B Müşterisi" }, HttpStatusCode.Created);
        var quoteB = await PostWithCsrfAsync<QuoteDto>(clientB, csrfB, "/api/v1/quotes", new
        {
            customerId = customerB.Id,
            title = "B Teklifi",
            amount = 500000m
        }, HttpStatusCode.Created);

        // Org A lists -> empty
        var orgAPipeline = await clientA.GetFromJsonAsync<QuotesPipelineDto>("/api/v1/quotes?status=all");
        Assert.NotNull(orgAPipeline);
        Assert.Empty(orgAPipeline.Quotes);

        // Org A reads Org B quote -> 404
        using var readCross = await clientA.GetAsync($"/api/v1/quotes/{quoteB.Id}");
        Assert.Equal(HttpStatusCode.NotFound, readCross.StatusCode);

        // Org A creates quote with Org B's customer -> 404
        using var crossQuoteReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/quotes")
        {
            Content = JsonContent.Create(new { customerId = customerB.Id, title = "Sızma", amount = 1000m })
        };
        crossQuoteReq.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrfA);
        using var crossQuoteResp = await clientA.SendAsync(crossQuoteReq);
        Assert.Equal(HttpStatusCode.NotFound, crossQuoteResp.StatusCode);

        // Org A adds revision to Org B's quote -> 404
        using var crossRevReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/quotes/{quoteB.Id}/revisions")
        {
            Content = JsonContent.Create(new { amount = 1m })
        };
        crossRevReq.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrfA);
        using var crossRevResp = await clientA.SendAsync(crossRevReq);
        Assert.Equal(HttpStatusCode.NotFound, crossRevResp.StatusCode);

        // Org A updates Org B's customer -> 404
        using var crossCustPut = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/customers/{customerB.Id}")
        {
            Content = JsonContent.Create(new { name = "Ele Geçirildi" })
        };
        crossCustPut.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrfA);
        using var crossCustPutResp = await clientA.SendAsync(crossCustPut);
        Assert.Equal(HttpStatusCode.NotFound, crossCustPutResp.StatusCode);

        // Org A changes Org B's quote status -> 404
        using var crossStatusReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/quotes/{quoteB.Id}/status")
        {
            Content = JsonContent.Create(new { targetStatus = "Sent" })
        };
        crossStatusReq.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrfA);
        using var crossStatusResp = await clientA.SendAsync(crossStatusReq);
        Assert.Equal(HttpStatusCode.NotFound, crossStatusResp.StatusCode);

        // Org A creates quote referencing Org B's ownerUserId -> 404
        var customerA = await PostWithCsrfAsync<CustomerDto>(clientA, csrfA, "/api/v1/customers", new { name = "A Müşterisi" }, HttpStatusCode.Created);
        using var crossOwnerReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/quotes")
        {
            Content = JsonContent.Create(new { customerId = customerA.Id, title = "Sızma Sorumlu", amount = 1000m, ownerUserId = quoteB.OwnerUserId })
        };
        crossOwnerReq.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrfA);
        using var crossOwnerResp = await clientA.SendAsync(crossOwnerReq);
        Assert.Equal(HttpStatusCode.NotFound, crossOwnerResp.StatusCode);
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

    private static async Task<(HttpClient Client, string Csrf)> RegisterAndSignInAsync(
        WebApplicationFactory<Program> factory,
        string orgName,
        string email)
    {
        var client = CreateCookieClient(factory);
        using var reg = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            organizationName = orgName,
            fullName = "Sahip",
            email,
            password = "Parola123"
        });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        var csrf = AuthAndTenancyIntegrationTests.ExtractCookieValue(reg, AuthCookieHelper.CsrfCookieName);
        return (client, csrf);
    }

    private static async Task<T> PostWithCsrfAsync<T>(
        HttpClient client,
        string csrf,
        string url,
        object body,
        HttpStatusCode expected)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        req.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrf);
        using var resp = await client.SendAsync(req);
        Assert.Equal(expected, resp.StatusCode);
        return (await resp.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task<T> PutWithCsrfAsync<T>(
        HttpClient client,
        string csrf,
        string url,
        object body,
        HttpStatusCode expected)
    {
        using var req = new HttpRequestMessage(HttpMethod.Put, url) { Content = JsonContent.Create(body) };
        req.Headers.Add(AuthCookieHelper.CsrfHeaderName, csrf);
        using var resp = await client.SendAsync(req);
        Assert.Equal(expected, resp.StatusCode);
        return (await resp.Content.ReadFromJsonAsync<T>())!;
    }
}
