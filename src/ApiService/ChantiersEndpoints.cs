using System.Security.Claims;
using BatiPass.ApiService.Data;
using BatiPass.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatiPass.ApiService;

public static class ChantiersEndpoints
{
    public static void MapperChantiers(this WebApplication app)
    {
        var route = app.MapGroup("/api/chantiers")
            .RequireAuthorization(policy =>
                policy
                    .RequireAuthenticatedUser()
                    .RequireRole(Roles.SousTraitant)
                    .RequireClaim("sub")
            );
        route.MapGet("/", ListerAsync);
        route.MapPost("/", CreerAsync);
        route.MapGet("/{id:guid}", LireAsync);
        route.MapGet("/{id:guid}/synthese", SyntheseAsync);
        route.MapPut("/{id:guid}", ModifierAsync);
        route.MapPost("/{id:guid}/factures/auditer", Audits.AuditerAsync);
        route.MapGet("/{id:guid}/factures", Audits.HistoriqueAsync);
    }

    private static async Task<IResult> ListerAsync(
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

        var chantiers = await db
            .Chantiers.AsNoTracking()
            .Where(chantier =>
                chantier.Entreprise != null && chantier.Entreprise.ProprietaireSub == sub
            )
            .OrderBy(chantier => chantier.Nom)
            .Select(chantier => new ChantierDto(
                chantier.Id,
                chantier.Nom,
                chantier.ClientNom,
                chantier.ClientSiret,
                chantier.TypeMarche,
                chantier.MontantHt,
                chantier.RetenueActive,
                chantier.TauxRetenue,
                chantier.CodeServiceChorus,
                chantier.NumeroEngagement,
                chantier.DateSignatureContrat,
                chantier.DateFinPrevue,
                chantier.DateOuvertureTravaux,
                chantier.AssuranceDecennaleRequise,
                chantier.AutoliquidationRequise,
                chantier.RetenueParCaution
            ))
            .ToListAsync(ct);
        return Results.Ok(chantiers);
    }

    private static async Task<IResult> CreerAsync(
        ChantierSaisie saisie,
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

        var donnees = saisie.Normaliser();
        if (donnees.Valider() is string erreur)
            return Results.BadRequest(erreur);

        var entrepriseId = await db
            .Entreprises.Where(entreprise => entreprise.ProprietaireSub == sub)
            .Select(entreprise => (Guid?)entreprise.Id)
            .SingleOrDefaultAsync(ct);
        if (entrepriseId is null)
            return Results.Conflict("Créez d’abord la fiche de votre entreprise.");

        var chantier = CreerEntite(donnees, entrepriseId.Value);
        db.Chantiers.Add(chantier);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/chantiers/{chantier.Id}", VersDto(chantier));
    }

    private static async Task<IResult> LireAsync(
        Guid id,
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

        var chantier = await db
            .Chantiers.AsNoTracking()
            .Where(chantier =>
                chantier.Id == id
                && chantier.Entreprise != null
                && chantier.Entreprise.ProprietaireSub == sub
            )
            .Select(chantier => new ChantierDto(
                chantier.Id,
                chantier.Nom,
                chantier.ClientNom,
                chantier.ClientSiret,
                chantier.TypeMarche,
                chantier.MontantHt,
                chantier.RetenueActive,
                chantier.TauxRetenue,
                chantier.CodeServiceChorus,
                chantier.NumeroEngagement,
                chantier.DateSignatureContrat,
                chantier.DateFinPrevue,
                chantier.DateOuvertureTravaux,
                chantier.AssuranceDecennaleRequise,
                chantier.AutoliquidationRequise,
                chantier.RetenueParCaution
            ))
            .SingleOrDefaultAsync(ct);
        return chantier is null ? Results.NotFound() : Results.Ok(chantier);
    }

    private static async Task<IResult> SyntheseAsync(
        Guid id,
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

        var chantier = await db
            .Chantiers.AsNoTracking()
            .Where(item =>
                item.Id == id && item.Entreprise != null && item.Entreprise.ProprietaireSub == sub
            )
            .Include(item => item.Entreprise)
                .ThenInclude(proprietaire => proprietaire!.DocumentsVigilance)
            .SingleOrDefaultAsync(ct);
        if (chantier?.Entreprise is not { } entreprise)
            return Results.NotFound();

        var aujourdHui = DateOnly.FromDateTime(DateTime.Today);
        var pieces = TypesDocument
            .Tous.Select(type =>
            {
                var documents = entreprise
                    .DocumentsVigilance.Where(document => document.Type == type)
                    .OrderByDescending(document => document.DateDepotUtc)
                    .ToArray();
                var selection = documents.FirstOrDefault(document =>
                    document.StatutValidation == StatutsDocument.Validee
                    && document.DateEmission <= aujourdHui
                    && document.DateExpiration >= aujourdHui
                ) ?? documents.FirstOrDefault();
                var etat = selection switch
                {
                    null => "Manquante",
                    { StatutValidation: StatutsDocument.EnAttente } => "En attente de validation",
                    { StatutValidation: StatutsDocument.Refusee } => "Refusée",
                    { DateExpiration: var expiration } when expiration < aujourdHui => "Expirée",
                    { DateEmission: var emission } when emission > aujourdHui =>
                        "Pas encore valide",
                    { StatutValidation: StatutsDocument.Validee } => "Valide",
                    _ => "À contrôler",
                };
                return new SynthesePieceDto(
                    type,
                    etat,
                    selection?.Reference,
                    selection?.DateExpiration
                );
            })
            .ToArray();

        return Results.Ok(
            new SyntheseChantierDto(
                new(
                    entreprise.RaisonSociale,
                    entreprise.Siret,
                    entreprise.Metier,
                    entreprise.EmailContact
                ),
                VersDto(chantier),
                pieces
            )
        );
    }

    private static async Task<IResult> ModifierAsync(
        Guid id,
        ChantierSaisie saisie,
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

        var donnees = saisie.Normaliser();
        if (donnees.Valider() is string erreur)
            return Results.BadRequest(erreur);

        var chantier = await db.Chantiers.SingleOrDefaultAsync(
            item =>
                item.Id == id && item.Entreprise != null && item.Entreprise.ProprietaireSub == sub,
            ct
        );
        if (chantier is null)
            return Results.NotFound();

        Appliquer(chantier, donnees);
        await db.SaveChangesAsync(ct);
        return Results.Ok(VersDto(chantier));
    }

    private static Chantier CreerEntite(ChantierSaisie saisie, Guid entrepriseId)
    {
        return new Chantier
        {
            Id = Guid.NewGuid(),
            EntrepriseId = entrepriseId,
            Nom = saisie.Nom,
            ClientNom = saisie.ClientNom,
            ClientSiret = saisie.ClientSiret,
            TypeMarche = saisie.TypeMarche,
            MontantHt = saisie.MontantHt,
            RetenueActive = saisie.RetenueActive,
            TauxRetenue = saisie.TauxRetenue,
            DateSignatureContrat = saisie.DateSignatureContrat,
            DateFinPrevue = saisie.DateFinPrevue,
            DateOuvertureTravaux = saisie.DateOuvertureTravaux,
            AssuranceDecennaleRequise = saisie.AssuranceDecennaleRequise,
            AutoliquidationRequise = saisie.AutoliquidationRequise,
            RetenueParCaution = saisie.RetenueParCaution,
            CodeServiceChorus = saisie.CodeServiceChorus,
            NumeroEngagement = saisie.NumeroEngagement,
        };
    }

    private static void Appliquer(Chantier chantier, ChantierSaisie saisie)
    {
        chantier.Nom = saisie.Nom;
        chantier.ClientNom = saisie.ClientNom;
        chantier.ClientSiret = saisie.ClientSiret;
        chantier.TypeMarche = saisie.TypeMarche;
        chantier.MontantHt = saisie.MontantHt;
        chantier.RetenueActive = saisie.RetenueActive;
        chantier.TauxRetenue = saisie.TauxRetenue;
        chantier.DateSignatureContrat = saisie.DateSignatureContrat;
        chantier.DateFinPrevue = saisie.DateFinPrevue;
        chantier.DateOuvertureTravaux = saisie.DateOuvertureTravaux;
        chantier.AssuranceDecennaleRequise = saisie.AssuranceDecennaleRequise;
        chantier.AutoliquidationRequise = saisie.AutoliquidationRequise;
        chantier.RetenueParCaution = saisie.RetenueParCaution;
        chantier.CodeServiceChorus = saisie.CodeServiceChorus;
        chantier.NumeroEngagement = saisie.NumeroEngagement;
    }

    private static ChantierDto VersDto(Chantier chantier) =>
        new(
            chantier.Id,
            chantier.Nom,
            chantier.ClientNom,
            chantier.ClientSiret,
            chantier.TypeMarche,
            chantier.MontantHt,
            chantier.RetenueActive,
            chantier.TauxRetenue,
            chantier.CodeServiceChorus,
            chantier.NumeroEngagement,
            chantier.DateSignatureContrat,
            chantier.DateFinPrevue,
            chantier.DateOuvertureTravaux,
            chantier.AssuranceDecennaleRequise,
            chantier.AutoliquidationRequise,
            chantier.RetenueParCaution
        );
}
