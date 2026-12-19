using System.Security.Claims;
using BatiPass.ApiService.Data;
using BatiPass.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatiPass.ApiService;

public static class DocumentsEndpoints
{
    public static void MapperDocuments(this WebApplication app)
    {
        var route = app.MapGroup("/api/documents")
            .RequireAuthorization(policy =>
                policy
                    .RequireAuthenticatedUser()
                    .RequireRole(Roles.SousTraitant)
                    .RequireClaim("sub")
            );
        route.MapGet("/", ListerAsync);
        route.MapGet("/{id:guid}", LireMetadonneesAsync);
        route.MapPost("/", DeposerAsync).DisableAntiforgery();
        route.MapGet("/{id:guid}/fichier", LireFichierAsync);
    }

    internal static async Task<IResult> ListerAsync(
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

        var documents = await db
            .DocumentsVigilance.AsNoTracking()
            .Where(document =>
                document.Entreprise != null && document.Entreprise.ProprietaireSub == sub
            )
            .OrderByDescending(document => document.DateDepotUtc)
            .Select(document => new
            {
                document.Id,
                document.Type,
                document.Reference,
                document.DateEmission,
                document.DateExpiration,
                document.StatutValidation,
                document.MotifRefus,
                document.DateDepotUtc,
                document.RemplaceDocumentId,
            })
            .ToListAsync(ct);

        var aujourdHui = DateOnly.FromDateTime(DateTime.Today);
        return Results.Ok(
            documents.Select(document =>
            {
                var (etat, jours) = CalculEcheanceDocument.Evaluer(
                    document.DateExpiration,
                    aujourdHui
                );
                return new DocumentVigilanceDto(
                    document.Id,
                    document.Type,
                    document.Reference,
                    document.DateEmission,
                    document.DateExpiration,
                    document.StatutValidation,
                    document.MotifRefus,
                    document.DateDepotUtc,
                    document.RemplaceDocumentId,
                    etat,
                    jours
                );
            })
        );
    }

    private static async Task<IResult> DeposerAsync(
        [FromForm] DeposerDocumentForm formulaire,
        ClaimsPrincipal user,
        [FromServices] BatiPassDbContext? db,
        DocumentStorage stockage,
        CancellationToken ct
    )
    {
        var sub = user.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(sub))
            return Results.Forbid();
        if (db is null)
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

        var type = formulaire.Type?.Trim();
        var reference = formulaire.Reference?.Trim();
        if (type is null || !TypesDocument.EstValide(type))
            return Results.BadRequest("Choisissez une catégorie de justificatif reconnue.");
        if (string.IsNullOrWhiteSpace(reference) || reference.Length > 100)
            return Results.BadRequest("La référence doit contenir de 1 à 100 caractères.");
        if (
            formulaire.DateEmission > DateOnly.FromDateTime(DateTime.Today)
            || formulaire.DateExpiration < formulaire.DateEmission
        )
            return Results.BadRequest("Vérifiez les dates d’émission et d’expiration.");
        if (formulaire.Fichier is null || formulaire.Fichier.Length == 0)
            return Results.BadRequest("Sélectionnez un fichier PDF.");
        if (formulaire.Fichier.Length > LimitesDocument.TailleMaximaleFichier)
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        if (!await EstUnPdfAsync(formulaire.Fichier, ct))
            return Results.BadRequest("Le fichier sélectionné n’est pas un PDF valide.");

        var entreprise = await db.Entreprises.SingleOrDefaultAsync(
            e => e.ProprietaireSub == sub,
            ct
        );
        if (entreprise is null)
            return Results.Conflict("Créez d’abord la fiche de votre entreprise.");

        var precedentId = await db
            .DocumentsVigilance.Where(document =>
                document.EntrepriseId == entreprise.Id && document.Type == type
            )
            .OrderByDescending(document => document.DateDepotUtc)
            .Select(document => (Guid?)document.Id)
            .FirstOrDefaultAsync(ct);
        var cle = Guid.NewGuid().ToString("N");
        await using (var source = formulaire.Fichier.OpenReadStream())
            await stockage.EnregistrerAsync(cle, source, ct);

        var document = new DocumentVigilance
        {
            Id = Guid.NewGuid(),
            EntrepriseId = entreprise.Id,
            Type = type,
            Reference = reference,
            DateEmission = formulaire.DateEmission,
            DateExpiration = formulaire.DateExpiration,
            CleStockage = cle,
            DateDepotUtc = DateTimeOffset.UtcNow,
            RemplaceDocumentId = precedentId,
        };
        var enregistre = false;
        try
        {
            db.DocumentsVigilance.Add(document);
            await db.SaveChangesAsync(ct);
            enregistre = true;
            return Results.Created(
                $"/api/documents/{document.Id}",
                VersDto(document, DateOnly.FromDateTime(DateTime.Today))
            );
        }
        finally
        {
            if (!enregistre)
                stockage.Supprimer(cle);
        }
    }

    private static async Task<IResult> LireMetadonneesAsync(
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

        var document = await db
            .DocumentsVigilance.AsNoTracking()
            .Where(item =>
                item.Id == id && item.Entreprise != null && item.Entreprise.ProprietaireSub == sub
            )
            .SingleOrDefaultAsync(ct);
        return document is null
            ? Results.NotFound()
            : Results.Ok(VersDto(document, DateOnly.FromDateTime(DateTime.Today)));
    }

    private static DocumentVigilanceDto VersDto(DocumentVigilance document, DateOnly aujourdHui)
    {
        var (etat, jours) = CalculEcheanceDocument.Evaluer(document.DateExpiration, aujourdHui);
        return new DocumentVigilanceDto(
            document.Id,
            document.Type,
            document.Reference,
            document.DateEmission,
            document.DateExpiration,
            document.StatutValidation,
            document.MotifRefus,
            document.DateDepotUtc,
            document.RemplaceDocumentId,
            etat,
            jours
        );
    }

    internal static async Task<IResult> LireFichierAsync(
        Guid id,
        ClaimsPrincipal user,
        [FromServices] BatiPassDbContext? db,
        DocumentStorage stockage,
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

        var cle = await db
            .DocumentsVigilance.AsNoTracking()
            .Where(document =>
                document.Id == id
                && document.Entreprise != null
                && document.Entreprise.ProprietaireSub == sub
            )
            .Select(document => document.CleStockage)
            .SingleOrDefaultAsync(ct);
        if (cle is null || !stockage.Existe(cle))
            return Results.NotFound();

        return Results.File(stockage.Ouvrir(cle), "application/pdf", $"justificatif-{id:N}.pdf");
    }

    internal static async Task<IResult> LireFichierAdminAsync(
        Guid id,
        [FromServices] BatiPassDbContext? db,
        DocumentStorage stockage,
        HttpResponse response,
        CancellationToken ct
    )
    {
        response.Headers.CacheControl = "private, no-store";
        if (db is null)
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

        var cle = await db
            .DocumentsVigilance.AsNoTracking()
            .Where(document => document.Id == id)
            .Select(document => document.CleStockage)
            .SingleOrDefaultAsync(ct);
        if (cle is null || !stockage.Existe(cle))
            return Results.NotFound();

        return Results.File(stockage.Ouvrir(cle), "application/pdf", $"justificatif-{id:N}.pdf");
    }

    private static async Task<bool> EstUnPdfAsync(IFormFile fichier, CancellationToken ct)
    {
        await using var stream = fichier.OpenReadStream();
        var signature = new byte[5];
        var lus = await stream.ReadAsync(signature, ct);
        return lus == signature.Length && signature.AsSpan().SequenceEqual("%PDF-"u8);
    }
}

public sealed record DeposerDocumentForm(
    string? Type,
    string? Reference,
    DateOnly DateEmission,
    DateOnly DateExpiration,
    IFormFile? Fichier
);
