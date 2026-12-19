using System.Globalization;
using System.Security.Claims;
using BatiPass.Shared;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace BatiPass.Web;

public static class Authentification
{
    private const string Cookie = CookieAuthenticationDefaults.AuthenticationScheme;
    private const string Oidc = OpenIdConnectDefaults.AuthenticationScheme;

    public static void AjouterConnexion(this WebApplicationBuilder builder)
    {
        builder.Services.AddAuthorization();
        builder.Services.AddCascadingAuthenticationState();
        var auth = builder
            .Services.AddAuthentication(Cookie)
            .AddCookie(options =>
            {
                options.LoginPath = "/connexion";
                options.AccessDeniedPath = "/acces-refuse";
                options.Cookie.Name = "__Host-BatiPass";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.HttpOnly = true;
                options.SlidingExpiration = false;
            });

        var configuration = builder.Configuration.GetSection("Authentication");
        var authority = configuration["Authority"];
        var secret = configuration["ClientSecret"];
        if (
            builder.Environment.IsDevelopment()
            && authority == "http://localhost:8090/realms/batipass"
        )
            secret ??= configuration["LocalClientSecret"];

        // Le simulateur public reste utilisable sans serveur d’identité.
        if (string.IsNullOrWhiteSpace(authority) || string.IsNullOrWhiteSpace(secret))
            return;

        if (builder.Environment.IsDevelopment())
        {
            builder.Services.AddMemoryCache();
            builder.Services.AddSingleton<SessionsLocales>();
            builder
                .Services.AddOptions<CookieAuthenticationOptions>(Cookie)
                .Configure<SessionsLocales>((options, sessions) => options.SessionStore = sessions);
        }

        auth.AddOpenIdConnect(Oidc, options =>
        {
            options.Authority = authority;
            options.RequireHttpsMetadata = !(
                builder.Environment.IsDevelopment() && new Uri(authority).IsLoopback
            );
            options.ClientId = "batipass-web";
            options.ClientSecret = secret;
            options.ResponseType = OpenIdConnectResponseType.Code;
            options.UsePkce = true;
            options.MapInboundClaims = false;
            options.SaveTokens = true;
            options.Scope.Add("batipass-api");
            options.TokenValidationParameters.NameClaimType = "name";
            options.TokenValidationParameters.RoleClaimType = "role";
            options.Events.OnTicketReceived = context =>
            {
                var props = context.Properties!;
                if (
                    !DateTimeOffset.TryParse(
                        props.GetTokenValue("expires_at"),
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out var expiresAt
                    )
                )
                {
                    context.Fail("Durée de session absente.");
                    return Task.CompletedTask;
                }
                context.ReturnUri = Accueil(context.Principal!);
                props.ExpiresUtc = expiresAt;
                props.AllowRefresh = false;
                return Task.CompletedTask;
            };
            options.Events.OnRemoteFailure = context =>
            {
                context.HandleResponse();
                context.Response.Redirect("/connexion-indisponible");
                return Task.CompletedTask;
            };
        });
    }

    private static string Accueil(ClaimsPrincipal user) =>
        user.IsInRole(Roles.AdminConformite) && !user.IsInRole(Roles.SousTraitant)
            ? "/admin/validation"
            : "/coffre-fort";

    public static void MapperConnexion(this WebApplication app)
    {
        app.MapGet("/connexion", async (HttpContext http, IAuthenticationSchemeProvider schemes) =>
        {
            if (http.User.Identity?.IsAuthenticated == true)
                return Results.LocalRedirect(Accueil(http.User));
            if (!http.Request.IsHttps || await schemes.GetSchemeAsync(Oidc) is null)
                return Results.LocalRedirect("/connexion-indisponible");

            try
            {
                // Supprime aussi les fragments éventuels d’une ancienne session expirée.
                if (http.Request.Cookies.ContainsKey("__Host-BatiPass"))
                    await http.SignOutAsync(Cookie);
                await http.ChallengeAsync(
                    Oidc,
                    new AuthenticationProperties { RedirectUri = "/coffre-fort" }
                );
                return Results.Empty;
            }
            catch (Exception ex)
                when (ex
                        is HttpRequestException
                            or InvalidOperationException
                            or TaskCanceledException
                )
            {
                return Results.LocalRedirect("/connexion-indisponible");
            }
        });

        app.MapPost("/deconnexion", async (HttpContext http, IAntiforgery antiforgery) =>
            {
                if (!await antiforgery.IsRequestValidAsync(http))
                    return Results.BadRequest();

                return Results.SignOut(
                    new AuthenticationProperties { RedirectUri = "/" },
                    [Cookie, Oidc]
                );
            })
            .RequireAuthorization();
    }
}
