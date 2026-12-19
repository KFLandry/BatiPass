using BatiPass.ApiService.Data;
using BatiPass.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatiPass.ApiService;

public static class AdministrationEndpoints
{
    public static void MapperAdministration(this WebApplication app)
    {
        var route = app.MapGroup("/api/admin")
            .RequireAuthorization(policy => policy.RequireRole(Roles.AdminConformite));
        route.MapGet("/dossiers", ListerDossiersAsync);
        route.MapGet("/documents/{id:guid}/fichier", DocumentsEndpoints.LireFichierAdminAsync);
        route.MapPatch("/documents/{id:guid}/decision", DeciderAsync);
    }

    private static async Task<IResult> ListerDossiersAsync(
        [FromServices] BatiPassDbContext? db,
        HttpResponse response,
        CancellationToken ct
    )
    {
        response.Headers.CacheControl = "private, no-store";
        if (db is null)
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

        var documents = await (
            from document in db.DocumentsVigilance.AsNoTracking()
            join entreprise in db.Entreprises.AsNoTracking()
                on document.EntrepriseId equals entreprise.Id
            where document.StatutValidation == StatutsDocument.EnAttente
            orderby document.DateDepotUtc
            select new
            {
                document.Id,
                document.EntrepriseId,
                entreprise.RaisonSociale,
                document.Type,
                document.Reference,
                document.DateEmission,
                document.DateExpiration,
                document.DateDepotUtc,
            }
        ).ToListAsync(ct);
        var aujourdHui = DateOnly.FromDateTime(DateTime.Today);
        return Results.Ok(
            documents.Select(document =>
            {
                var (etat, jours) = CalculEcheanceDocument.Evaluer(
                    document.DateExpiration,
                    aujourdHui
                );
                return new DocumentAdminDto(
                    document.Id,
                    document.EntrepriseId,
                    document.RaisonSociale,
                    document.Type,
                    document.Reference,
                    document.DateEmission,
                    document.DateExpiration,
                    document.DateDepotUtc,
                    etat,
                    jours
                );
            })
        );
    }

    private static async Task<IResult> DeciderAsync(
        Guid id,
        DecisionDocumentDto decision,
        [FromServices] BatiPassDbContext? db,
        CancellationToken ct
    )
    {
        if (db is null)
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        var motif = decision.Motif?.Trim();
        if (!decision.Approuver && string.IsNullOrWhiteSpace(motif))
            return Results.BadRequest("Un motif est obligatoire pour refuser une pièce.");
        if (motif?.Length > 500)
            return Results.BadRequest("Le motif est limité à 500 caractères.");

        var document = await db.DocumentsVigilance.SingleOrDefaultAsync(d => d.Id == id, ct);
        if (document is null)
            return Results.NotFound();
        if (document.StatutValidation != StatutsDocument.EnAttente)
            return Results.Conflict("Cette pièce a déjà été examinée.");

        document.StatutValidation = decision.Approuver
            ? StatutsDocument.Validee
            : StatutsDocument.Refusee;
        document.MotifRefus = decision.Approuver ? null : motif;
        document.DateDecisionUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Results.Ok(
            new
            {
                document.Id,
                document.StatutValidation,
                document.MotifRefus,
                document.DateDecisionUtc,
            }
        );
    }
}
