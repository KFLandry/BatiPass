using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using BatiPass.ApiService.Data;
using BatiPass.Shared;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace BatiPass.Tests;

public sealed class EntrepriseApiFactory : WebApplicationFactory<BatiPassDbContext>
{
    private const string Issuer = "https://identity.test/realms/batipass";
    private readonly SymmetricSecurityKey key = new(RandomNumberGenerator.GetBytes(32));
    private readonly string database = Guid.NewGuid().ToString();
    private readonly string storageRoot = Path.Combine(
        Path.GetTempPath(),
        "BatiPass-tests",
        Guid.NewGuid().ToString("N")
    );

    public string StorageRoot => storageRoot;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:batipass", "");
        builder.UseSetting("DocumentStorage:RootPath", storageRoot);
        builder.ConfigureServices(services =>
        {
            services.AddDbContext<BatiPassDbContext>(options =>
                options.UseInMemoryDatabase(database)
            );
            services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.Authority = null;
                options.Configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
                options.Configuration.SigningKeys.Add(key);
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(storageRoot))
            Directory.Delete(storageRoot, recursive: true);
    }

    public HttpClient Client(
        string? sub,
        string role = Roles.SousTraitant,
        string audience = "batipass-api",
        string issuer = Issuer,
        bool expired = false
    )
    {
        var client = CreateClient();
        var identity = new ClaimsIdentity([new Claim("role", role)]);
        if (sub is not null)
            identity.AddClaim(new Claim("sub", sub));
        var now = DateTime.UtcNow;
        var token = new JsonWebTokenHandler().CreateToken(
            new SecurityTokenDescriptor
            {
                Issuer = issuer,
                Audience = audience,
                Subject = identity,
                IssuedAt = now.AddMinutes(-5),
                NotBefore = now.AddMinutes(-5),
                Expires = expired ? now.AddMinutes(-1) : now.AddMinutes(5),
                SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
            }
        );
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

public sealed class EntrepriseApiTests(EntrepriseApiFactory factory)
    : IClassFixture<EntrepriseApiFactory>
{
    private const string Route = "/api/entreprise/moi";
    private const string DocumentsRoute = "/api/documents";
    private static readonly IdentiteEntreprise Atelier = new("Atelier", "91482035200013");

    private static async Task VerifierRefus(HttpClient client, HttpStatusCode attendu)
    {
        using (client)
        {
            Assert.Equal(attendu, (await client.GetAsync(Route)).StatusCode);
            Assert.Equal(attendu, (await client.PutAsJsonAsync(Route, Atelier)).StatusCode);
            Assert.Equal(attendu, (await client.GetAsync(DocumentsRoute)).StatusCode);
            Assert.Equal(attendu, (await client.GetAsync("/api/chantiers")).StatusCode);
        }
    }

    [Fact]
    public async Task LectureEtEcritureExigentUnJetonValide()
    {
        await VerifierRefus(factory.CreateClient(), HttpStatusCode.Unauthorized);
        await VerifierRefus(
            factory.Client("a", audience: "autre-api"),
            HttpStatusCode.Unauthorized
        );
        await VerifierRefus(
            factory.Client("a", issuer: "https://autre.test"),
            HttpStatusCode.Unauthorized
        );
        await VerifierRefus(factory.Client("a", expired: true), HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task LeRoleEtLeProprietaireSontObligatoires()
    {
        await VerifierRefus(
            factory.Client("controle", Roles.AdminConformite),
            HttpStatusCode.Forbidden
        );
        await VerifierRefus(factory.Client(null), HttpStatusCode.Forbidden);
        await VerifierRefus(factory.Client(" "), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ChaqueCompteLitEtModifieUniquementSaFiche()
    {
        using var a = factory.Client("atelier");
        using var b = factory.Client("chantier");
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync(Route, Atelier)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync(Route)).StatusCode);

        var demande = new
        {
            RaisonSociale = "Chantier",
            Siret = "12345678901237",
            ProprietaireSub = "atelier",
        };
        Assert.Equal(HttpStatusCode.OK, (await b.PutAsJsonAsync(Route, demande)).StatusCode);
        var modification = new IdentiteEntreprise("Chantier B", demande.Siret);
        Assert.Equal(HttpStatusCode.OK, (await b.PutAsJsonAsync(Route, modification)).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await b.PutAsJsonAsync(Route, modification with { Siret = "000" })).StatusCode
        );
        Assert.Equal(
            Atelier.RaisonSociale,
            (await a.GetFromJsonAsync<FicheEntreprise>(Route))!.RaisonSociale
        );
        Assert.Equal(
            modification.RaisonSociale,
            (await b.GetFromJsonAsync<FicheEntreprise>(Route + "?sub=atelier"))!.RaisonSociale
        );
    }

    [Fact]
    public async Task ChaqueCompteNeLitQueLesMetadonneesDeSesDocuments()
    {
        var entrepriseA = NouvelleEntreprise($"documents-a-{Guid.NewGuid():N}");
        var entrepriseB = NouvelleEntreprise($"documents-b-{Guid.NewGuid():N}");
        var documentA = NouveauDocument(entrepriseA.Id, "URSSAF", "ATT-A");
        var documentB = NouveauDocument(entrepriseB.Id, "Kbis", "KBIS-B");

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatiPassDbContext>();
            db.Entreprises.AddRange(entrepriseA, entrepriseB);
            db.DocumentsVigilance.AddRange(documentA, documentB);
            await db.SaveChangesAsync();
        }
        Assert.True(Directory.Exists(factory.StorageRoot));

        using var a = factory.Client(entrepriseA.ProprietaireSub);
        using var b = factory.Client(entrepriseB.ProprietaireSub);
        using var response = await a.GetAsync(DocumentsRoute);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.Private);
        Assert.True(response.Headers.CacheControl?.NoStore);

        var documentsA = await response.Content.ReadFromJsonAsync<DocumentVigilanceDto[]>();
        var documentForA = Assert.Single(documentsA!);
        Assert.Equal(documentA.Id, documentForA.Id);
        Assert.Equal("ATT-A", documentForA.Reference);
        using var responseB = await b.GetAsync(DocumentsRoute);
        Assert.Equal(HttpStatusCode.OK, responseB.StatusCode);
        var documentsB = await responseB.Content.ReadFromJsonAsync<DocumentVigilanceDto[]>();
        Assert.Equal("KBIS-B", Assert.Single(documentsB!).Reference);
    }

    private static Entreprise NouvelleEntreprise(string sub) =>
        new()
        {
            Id = Guid.NewGuid(),
            ProprietaireSub = sub,
            RaisonSociale = sub,
            Siret = "91482035200013",
            Metier = "",
            EmailContact = "",
        };

    private static DocumentVigilance NouveauDocument(
        Guid entrepriseId,
        string type,
        string reference
    ) =>
        new()
        {
            Id = Guid.NewGuid(),
            EntrepriseId = entrepriseId,
            Type = type,
            Reference = reference,
            DateEmission = new DateOnly(2026, 12, 1),
            DateExpiration = new DateOnly(2027, 12, 1),
            CleStockage = Guid.NewGuid().ToString("N"),
        };
}
