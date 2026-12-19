using BatiPass.Shared;
using Microsoft.AspNetCore.Mvc;

namespace BatiPass.Web;

public static class DocumentProxyEndpoints
{
    public static void MapperProxyDocuments(this WebApplication app)
    {
        app.MapGet(
                "/coffre-fort/documents/{id:guid}/fichier",
                async (Guid id, HttpContext context, DocumentApi api) =>
                    await api.ProxyFichierAsync(context, id)
            )
            .RequireAuthorization(policy => policy.RequireRole(Roles.SousTraitant));

        app.MapPost(
                "/coffre-fort/documents/deposer",
                async (
                    [FromForm] DeposerDocumentWebForm formulaire,
                    HttpContext context,
                    DocumentApi api
                ) =>
                {
                    var erreur = formulaire.Fichier is null
                        ? "Sélectionnez un fichier PDF."
                        : await api.DeposerAsync(
                            context,
                            formulaire.Type ?? "",
                            formulaire.Reference ?? "",
                            formulaire.DateEmission,
                            formulaire.DateExpiration,
                            formulaire.Fichier
                        );
                    var destination = erreur is null
                        ? "/coffre-fort/documents?depose=oui"
                        : $"/coffre-fort/documents?erreur={Uri.EscapeDataString(erreur)}";
                    return Results.Redirect(destination);
                }
            )
            .RequireAuthorization(policy => policy.RequireRole(Roles.SousTraitant));

        app.MapGet(
                "/admin/validation/{id:guid}/fichier",
                async (Guid id, HttpContext context, DocumentApi api) =>
                    await api.ProxyFichierAsync(context, id, administration: true)
            )
            .RequireAuthorization(policy => policy.RequireRole(Roles.AdminConformite));

        app.MapPost(
                "/admin/validation/decision",
                async (
                    [FromForm] DecisionDocumentWebForm formulaire,
                    HttpContext context,
                    AdministrationApi api
                ) =>
                {
                    var erreur = await api.DeciderAsync(
                        context,
                        formulaire.Id,
                        new DecisionDocumentDto(formulaire.Approuver, formulaire.Motif)
                    );
                    var destination = erreur is null
                        ? "/admin/validation?decision=ok"
                        : $"/admin/validation?erreur={Uri.EscapeDataString(erreur)}";
                    return Results.Redirect(destination);
                }
            )
            .RequireAuthorization(policy => policy.RequireRole(Roles.AdminConformite));
    }
}

public sealed record DeposerDocumentWebForm(
    string? Type,
    string? Reference,
    DateOnly DateEmission,
    DateOnly DateExpiration,
    IFormFile? Fichier
);

public sealed record DecisionDocumentWebForm(Guid Id, bool Approuver, string? Motif);
