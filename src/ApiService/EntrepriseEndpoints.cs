using System.Security.Claims;
using BatiPass.ApiService.Data;
using BatiPass.Shared;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BatiPass.ApiService;

public static class EntrepriseEndpoints
{
    public static void AjouterAuthentificationApi(this WebApplicationBuilder builder)
    {
        var keycloak = builder.Configuration["services:keycloak:https:0"];
        var authority = builder.Configuration["Authentication:Authority"]
            ?? (keycloak is null ? null : $"{keycloak.TrimEnd('/')}/realms/batipass");
        if (builder.Environment.IsDevelopment())
            authority ??= "http://localhost:8090/realms/batipass";

        builder
            .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = authority;
                options.Audience = "batipass-api";
                options.RequireHttpsMetadata = !(
                    builder.Environment.IsDevelopment()
                    && authority == "http://localhost:8090/realms/batipass"
                );
                options.MapInboundClaims = false;
                options.TokenValidationParameters.RoleClaimType = "role";
                options.TokenValidationParameters.ClockSkew = TimeSpan.Zero;
            });
        builder.Services.AddAuthorization();
    }

    public static void MapperEntreprise(this WebApplication app)
    {
        var route = app.MapGroup("/api/entreprise")
            .RequireAuthorization(policy =>
                policy
                    .RequireAuthenticatedUser()
                    .RequireRole(Roles.SousTraitant)
                    .RequireClaim("sub")
            );
        route.MapGet("/moi", LireFiche);
        route.MapPut("/moi", EnregistrerFiche);
    }

    private static async Task<IResult> EnregistrerFiche(
        IdentiteEntreprise saisie,
        ClaimsPrincipal user,
        [FromServices] BatiPassDbContext? db,
        CancellationToken ct
    )
    {
        var sub = user.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(sub))
            return Results.Forbid();
        if (db is null)
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

        var identite = saisie.Normaliser();
        if (identite.Valider() is string erreur)
            return Results.BadRequest(erreur);

        var entreprise = await db.Entreprises.SingleOrDefaultAsync(
            e => e.ProprietaireSub == sub,
            ct
        );
        if (entreprise is null)
        {
            entreprise = new Entreprise
            {
                Id = Guid.NewGuid(),
                ProprietaireSub = sub,
                RaisonSociale = identite.RaisonSociale,
                Siret = identite.Siret,
                Metier = "",
                EmailContact = "",
            };
            db.Entreprises.Add(entreprise);
        }
        else
        {
            entreprise.RaisonSociale = identite.RaisonSociale;
            entreprise.Siret = identite.Siret;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg
            )
        {
            return Results.Conflict(
                pg.ConstraintName == "IX_Entreprises_Siret"
                    ? "Ce SIRET est déjà associé à une entreprise."
                    : "Votre fiche vient d’être créée. Rechargez la page pour la consulter."
            );
        }
        return Results.Ok(
            new FicheEntreprise(
                entreprise.RaisonSociale,
                entreprise.Siret,
                entreprise.Metier,
                entreprise.EmailContact
            )
        );
    }

    private static async Task<IResult> LireFiche(
        ClaimsPrincipal user,
        [FromServices] BatiPassDbContext? db,
        HttpResponse response,
        CancellationToken ct
    )
    {
        response.Headers.CacheControl = "private, no-store";
        var sub = user.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(sub))
            return Results.Forbid();
        if (db is null)
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

        var fiche = await db
            .Entreprises.AsNoTracking()
            .Where(e => e.ProprietaireSub == sub)
            .Select(e => new FicheEntreprise(e.RaisonSociale, e.Siret, e.Metier, e.EmailContact))
            .SingleOrDefaultAsync(ct);
        return fiche is null ? Results.NotFound() : Results.Ok(fiche);
    }
}
