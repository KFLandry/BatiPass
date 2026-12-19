using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using BatiPass.Shared;
using BatiPass.Web;
using BatiPass.Web.Components;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BatiPass.Tests;

public class WebTestFactory : WebApplicationFactory<App>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureLogging(logging => logging.ClearProviders().AddConsole());
        builder.ConfigureServices(services =>
            services.AddDataProtection().UseEphemeralDataProtectionProvider()
        );
    }
}

public class WebSessionTests(WebTestFactory factory) : IClassFixture<WebTestFactory>
{
    private HttpClient Client(
        string? role = null,
        string? accessToken = null,
        WebApplicationFactory<App>? server = null
    )
    {
        server ??= factory;
        var client = server.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost:7240"),
                AllowAutoRedirect = false,
            }
        );
        if (role is null)
            return client;

        // Le test crée un ticket du serveur de test. La connexion OIDC est vérifiée séparément.
        var scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        var options = server
            .Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(scheme);
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "Alex Martin"), new Claim(ClaimTypes.Role, role)],
            scheme
        );
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), scheme);
        if (accessToken is not null)
            ticket.Properties.StoreTokens([
                new AuthenticationToken { Name = "access_token", Value = accessToken },
            ]);
        client.DefaultRequestHeaders.Add(
            "Cookie",
            $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}"
        );
        return client;
    }

    [Theory]
    [InlineData(Roles.SousTraitant, "/coffre-fort")]
    [InlineData(Roles.AdminConformite, "/admin/validation")]
    public async Task ConnexionRedirigeVersLEspaceDuRole(string role, string destination)
    {
        using var client = Client(role);
        var response = await client.GetAsync("/connexion");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(destination, response.Headers.Location!.OriginalString);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/simulateur")]
    public async Task PublicPagesRemainAnonymous(string path)
    {
        using var client = Client();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task AnonymousRequestsStartLogin()
    {
        using var client = Client();
        var result = await client.GetAsync("/coffre-fort");
        Assert.Equal(HttpStatusCode.Redirect, result.StatusCode);
        Assert.Equal("/connexion", result.Headers.Location!.AbsolutePath);
    }

    [Fact]
    public async Task ControllerCannotReadSubcontractorPage()
    {
        using var client = Client(Roles.AdminConformite);
        var result = await client.GetAsync("/coffre-fort");
        Assert.Equal(HttpStatusCode.Redirect, result.StatusCode);
        Assert.Equal("/acces-refuse", result.Headers.Location!.AbsolutePath);
        var forbidden = await client.GetAsync(result.Headers.Location);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.DoesNotContain("Atelier Volta", await forbidden.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task SubcontractorHasPersonalizedWorkspace()
    {
        using var client = Client(Roles.SousTraitant);
        var page = await client.GetStringAsync("/coffre-fort");
        Assert.Contains("Alex Martin", page);
        Assert.Contains("__RequestVerificationToken", page);
        Assert.DoesNotContain("Camille Morel", page);
    }

    private sealed class FicheHandler(HttpStatusCode status) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken ct
        )
        {
            Assert.Equal("/api/entreprise/moi", request.RequestUri!.AbsolutePath);
            Assert.Equal("Bearer jeton-test", request.Headers.Authorization?.ToString());
            await Task.Yield();
            var response = new HttpResponseMessage(status);
            if (status == HttpStatusCode.OK)
                response.Content = JsonContent.Create(
                    new FicheEntreprise(
                        "Atelier Martin",
                        "12345678901237",
                        "Bois",
                        "alex@example.org"
                    )
                );
            return response;
        }
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "Atelier Martin")]
    [InlineData(HttpStatusCode.NotFound, "Première visite")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "Fiche indisponible")]
    public async Task WorkspaceWaitsForApiBeforeShowingTheRightView(
        HttpStatusCode status,
        string expected
    )
    {
        using var server = factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services
                    .AddHttpClient<EntrepriseApi>()
                    .ConfigurePrimaryHttpMessageHandler(() => new FicheHandler(status))
            )
        );
        using var client = Client(Roles.SousTraitant, "jeton-test", server);
        var page = WebUtility.HtmlDecode(await client.GetStringAsync("/coffre-fort"));
        Assert.Contains(expected, page);
        Assert.Equal(status == HttpStatusCode.NotFound, page.Contains("Première visite"));
        Assert.DoesNotContain("jeton-test", page);
    }

    [Fact]
    public async Task LogoutRequiresAValidPost()
    {
        using var client = Client(Roles.SousTraitant);
        Assert.Contains(
            (await client.GetAsync("/deconnexion")).StatusCode,
            new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed }
        );
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync("/deconnexion", null)).StatusCode
        );
    }

    [Fact]
    public async Task JustificatifsRequireSubcontractorAndShowOnlyApiDocuments()
    {
        const string route = "/coffre-fort/documents";
        using var anonymous = Client();
        using var controller = Client(Roles.AdminConformite);
        Assert.Equal(
            "/connexion",
            (await anonymous.GetAsync(route)).Headers.Location!.AbsolutePath
        );
        Assert.Equal(
            "/acces-refuse",
            (await controller.GetAsync(route)).Headers.Location!.AbsolutePath
        );
        using var server = factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services
                    .AddHttpClient<DocumentApi>()
                    .ConfigurePrimaryHttpMessageHandler(() => new DocumentsHandler())
            )
        );
        using var member = Client(Roles.SousTraitant, "jeton-test", server);
        var all = WebUtility.HtmlDecode(await member.GetStringAsync(route));
        Assert.Contains("Fichier PDF (10 Mo maximum)", all);
        Assert.Contains("__RequestVerificationToken", all);
        Assert.DoesNotContain("Démonstration", all);
        Assert.Contains("Expire dans 17 j", all);
        Assert.Contains("Expiré", all);
        var urgent = await member.GetStringAsync(route + "?filtre=renouveler");
        Assert.Contains("ATT-URSSAF", urgent);
        Assert.Contains("DEC-59", urgent);
        Assert.DoesNotContain("CIBTP-2026", urgent);
        var valid = await member.GetStringAsync(route + "?filtre=valides");
        Assert.Contains("KBIS-2026", valid);
        Assert.Contains("CIBTP-2026", valid);
        Assert.DoesNotContain("ATT-URSSAF", valid);
    }

    [Fact]
    public async Task ChantiersEtValidationSontProtegesParLeurRole()
    {
        using var anonymous = Client();
        using var member = Client(Roles.SousTraitant);
        using var admin = Client(Roles.AdminConformite);

        Assert.Equal(
            "/connexion",
            (await anonymous.GetAsync("/chantiers")).Headers.Location!.AbsolutePath
        );
        Assert.Equal(
            "/acces-refuse",
            (await admin.GetAsync("/chantiers")).Headers.Location!.AbsolutePath
        );
        Assert.Equal(
            "/connexion",
            (await anonymous.GetAsync("/admin/validation")).Headers.Location!.AbsolutePath
        );
        Assert.Equal(
            "/acces-refuse",
            (await member.GetAsync("/admin/validation")).Headers.Location!.AbsolutePath
        );
        var refus = await member.GetAsync("/acces-refuse");
        var contenuRefus = WebUtility.HtmlDecode(await refus.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Forbidden, refus.StatusCode);
        Assert.Contains("Votre compte ne dispose pas des droits nécessaires", contenuRefus);
        Assert.DoesNotContain("La fiche entreprise est réservée", contenuRefus);
        Assert.Contains("Mes chantiers", await member.GetStringAsync("/chantiers"));
        Assert.Contains(
            "Validation des justificatifs",
            await admin.GetStringAsync("/admin/validation")
        );
    }

    [Fact]
    public async Task ChantierPublicAfficheLesReferencesVidesEtRefuseUneSyntheseInaccessible()
    {
        var chantierId = Guid.NewGuid();
        using var server = factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services
                    .AddHttpClient<ChantierApi>()
                    .ConfigurePrimaryHttpMessageHandler(() => new ChantierHandler(chantierId))
            )
        );
        using var client = Client(Roles.SousTraitant, "jeton-test", server);
        var html = WebUtility.HtmlDecode(await client.GetStringAsync($"/chantiers/{chantierId:D}"));
        Assert.Matches(@"Code service Chorus Pro\s*:</strong>\s*À compléter", html);
        Assert.Matches(@"Numéro d’engagement\s*:</strong>\s*À compléter", html);

        var synthese = WebUtility.HtmlDecode(
            await client.GetStringAsync($"/chantiers/{chantierId:D}/synthese")
        );
        Assert.Contains("Ce chantier n’est pas accessible.", synthese);
        Assert.DoesNotContain("momentanément indisponible", synthese);
    }

    private sealed class ChantierHandler(Guid chantierId) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken ct
        )
        {
            var path = request.RequestUri!.AbsolutePath;
            HttpResponseMessage response;
            if (path.EndsWith("/synthese", StringComparison.Ordinal))
                response = new HttpResponseMessage(HttpStatusCode.NotFound);
            else if (path.EndsWith("/factures", StringComparison.Ordinal))
                response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(Array.Empty<object>()),
                };
            else
                response = new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(
                        new ChantierDto(
                            chantierId,
                            "Chantier public",
                            "Client",
                            "82351094600028",
                            "PublicChorus",
                            6000,
                            false,
                            0,
                            "",
                            null
                        )
                    ),
                };
            return Task.FromResult(response);
        }
    }

    [Fact]
    public async Task DepotDepuisLeFormulaireWebTransmetLePdfAvecLaSession()
    {
        using var server = factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services
                    .AddHttpClient<DocumentApi>()
                    .ConfigurePrimaryHttpMessageHandler(() => new DocumentPostHandler())
            )
        );
        using var client = Client(Roles.SousTraitant, "jeton-test", server);
        var page = await client.GetAsync("/coffre-fort/documents");
        var html = await page.Content.ReadAsStringAsync();
        var token = Regex
            .Match(html, "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")
            .Groups[1]
            .Value;
        Assert.False(string.IsNullOrWhiteSpace(token));

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(token), "__RequestVerificationToken");
        form.Add(new StringContent(TypesDocument.Urssaf), "Type");
        form.Add(new StringContent("ATT-NEW"), "Reference");
        form.Add(new StringContent("2026-12-01"), "DateEmission");
        form.Add(new StringContent("2027-12-01"), "DateExpiration");
        var pdf = new ByteArrayContent(Encoding.ASCII.GetBytes("%PDF-1.4\n"));
        pdf.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
            "application/pdf"
        );
        form.Add(pdf, "Fichier", "piece.pdf");
        using var post = await client.PostAsync("/coffre-fort/documents/deposer", form);
        Assert.Equal(HttpStatusCode.Redirect, post.StatusCode);
        Assert.Equal("/coffre-fort/documents?depose=oui", post.Headers.Location?.OriginalString);
    }

    private sealed class DocumentsHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken ct
        )
        {
            Assert.Equal("/api/documents", request.RequestUri!.AbsolutePath);
            Assert.Equal("Bearer jeton-test", request.Headers.Authorization?.ToString());
            var today = DateOnly.FromDateTime(DateTime.Today);
            var documents = new[]
            {
                new DocumentVigilanceDto(
                    Guid.NewGuid(),
                    TypesDocument.Urssaf,
                    "ATT-URSSAF",
                    today.AddDays(-180),
                    today.AddDays(-9),
                    StatutsDocument.Validee,
                    null,
                    DateTimeOffset.UtcNow,
                    null,
                    EtatEcheance.Expire,
                    -9
                ),
                new DocumentVigilanceDto(
                    Guid.NewGuid(),
                    TypesDocument.Decennale,
                    "DEC-59",
                    today.AddDays(-300),
                    today.AddDays(17),
                    StatutsDocument.EnAttente,
                    null,
                    DateTimeOffset.UtcNow,
                    null,
                    EtatEcheance.A_Renouveler,
                    17
                ),
                new DocumentVigilanceDto(
                    Guid.NewGuid(),
                    TypesDocument.Kbis,
                    "KBIS-2026",
                    today.AddDays(-20),
                    today.AddDays(50),
                    StatutsDocument.Validee,
                    null,
                    DateTimeOffset.UtcNow,
                    null,
                    EtatEcheance.Valide,
                    50
                ),
                new DocumentVigilanceDto(
                    Guid.NewGuid(),
                    TypesDocument.Cibtp,
                    "CIBTP-2026",
                    today.AddDays(-10),
                    today.AddDays(90),
                    StatutsDocument.Validee,
                    null,
                    DateTimeOffset.UtcNow,
                    null,
                    EtatEcheance.Valide,
                    90
                ),
            };
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(documents),
                }
            );
        }
    }

    private sealed class DocumentPostHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken ct
        )
        {
            Assert.Equal("Bearer jeton-test", request.Headers.Authorization?.ToString());
            if (request.Method == HttpMethod.Get)
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(Array.Empty<DocumentVigilanceDto>()),
                };

            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("/api/documents", request.RequestUri!.AbsolutePath);
            Assert.IsType<MultipartFormDataContent>(request.Content);
            var form = await request.Content.ReadAsStringAsync(ct);
            Assert.Contains("ATT-NEW", form);
            Assert.Contains("%PDF-1.4", form);
            return new HttpResponseMessage(HttpStatusCode.Created);
        }
    }
}
