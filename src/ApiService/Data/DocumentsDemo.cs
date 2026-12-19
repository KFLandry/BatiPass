using System.Text.Json;
using BatiPass.Shared;
using Microsoft.EntityFrameworkCore;

namespace BatiPass.ApiService.Data;

internal static class DocumentsDemo
{
    private sealed record Scenario(Piece[] DocumentsVigilance);

    private sealed record Piece(
        string Fichier,
        string TypeDocument,
        string Reference,
        DateOnly DateEmission,
        DateOnly DateExpiration,
        string? StatutDemoInitial
    );

    public static async Task InitialiserAsync(
        BatiPassDbContext db,
        DocumentStorage stockage,
        string dossier,
        CancellationToken ct
    )
    {
        var source = Path.Combine(dossier, "00_donnees_seeder_demo.json");
        if (!File.Exists(source))
            return;

        var id = Guid.Parse("f64ce8c9-85f4-4c06-b054-6bdd29958407");
        if (
            !await db.Entreprises.AnyAsync(
                e =>
                    e.Id == id
                    && e.Siret == "12345678901237"
                    && e.ProprietaireSub == "4265952c-2aa7-4974-a6a1-f3b2db6cf0e8",
                ct
            ) || await db.DocumentsVigilance.AnyAsync(d => d.EntrepriseId == id, ct)
        )
            return;

        var scenario = JsonSerializer.Deserialize<Scenario>(
            await File.ReadAllTextAsync(source, ct),
            JsonSerializerOptions.Web
        )!;
        var pieces = scenario.DocumentsVigilance.Where(p => p.StatutDemoInitial != null).ToArray();
        if (
            pieces.Any(p =>
                Path.GetFileName(p.Fichier) != p.Fichier
                || !p.Fichier.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
                || !File.Exists(Path.Combine(dossier, p.Fichier))
            )
        )
            return;

        var copies = new List<string>();
        try
        {
            foreach (var piece in pieces)
            {
                var documentId = Guid.NewGuid();
                var cle = documentId.ToString("N");
                await using var pdf = File.OpenRead(Path.Combine(dossier, piece.Fichier));
                await stockage.EnregistrerAsync(cle, pdf, ct);
                copies.Add(cle);
                var depot = new DateTimeOffset(
                    piece.DateEmission.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
                );
                db.DocumentsVigilance.Add(
                    new DocumentVigilance
                    {
                        Id = documentId,
                        EntrepriseId = id,
                        Type = piece.TypeDocument,
                        Reference = piece.Reference,
                        DateEmission = piece.DateEmission,
                        DateExpiration = piece.DateExpiration,
                        CleStockage = cle,
                        StatutValidation = StatutsDocument.Validee,
                        DateDepotUtc = depot,
                        DateDecisionUtc = depot,
                    }
                );
            }
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            foreach (var cle in copies)
                stockage.Supprimer(cle);
            throw;
        }
    }
}
