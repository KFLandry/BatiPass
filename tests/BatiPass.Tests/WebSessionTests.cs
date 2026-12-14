using System.Net;
using System.Security.Claims;
using BatiPass.Shared;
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
    private HttpClient Client(string? role = null)
    {
        var client = factory.CreateClient(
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
        var options = factory
            .Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(scheme);
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "Alex Martin"), new Claim(ClaimTypes.Role, role)],
            scheme
        );
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), scheme);
        client.DefaultRequestHeaders.Add(
            "Cookie",
            $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}"
        );
        return client;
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
}
