using System.Security.Claims;
using BatiPass.ApiService.Data;
using BatiPass.Shared;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatiPass.ApiService;

internal static class Audits
{
    private static IQueryable<Chantier> Accessible(BatiPassDbContext db, Guid id, string sub) =>
        db
            .Chantiers.AsNoTracking()
            .Where(c => c.Id == id && c.Entreprise != null && c.Entreprise.ProprietaireSub == sub);

    public static async Task<IResult> HistoriqueAsync(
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
            return Results.StatusCode(503);
        if (!await Accessible(db, id, sub).AnyAsync(ct))
            return Results.NotFound();
        var rapports = await db
            .FacturesSituations.AsNoTracking()
            .Where(f => f.ChantierId == id)
            .Include(f => f.Anomalies)
            .OrderByDescending(f => f.Id)
            .ToListAsync(ct);
        return Results.Ok(rapports.Select(Dto));
    }

    public static async Task<IResult> AuditerAsync(
        Guid id,
        SituationSaisie saisie,
        ClaimsPrincipal user,
        [FromServices] BatiPassDbContext? db,
        IValidator<SimulationFacture> validator,
        HttpResponse response,
        CancellationToken ct
    )
    {
        response.Headers.CacheControl = "private, no-store";
        var sub = user.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(sub))
            return Results.Forbid();
        if (db is null)
            return Results.StatusCode(503);
        // Sérialiser les dépôts simultanés d’un même chantier sur PostgreSQL.
        await using var transaction = db.Database.IsNpgsql()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;
        var chantier = await Accessible(db, id, sub).SingleOrDefaultAsync(ct);
        if (chantier is null)
            return Results.NotFound();
        if (saisie.Numero?.Length > 80)
            return Results.BadRequest("Le numéro de facture est limité à 80 caractères.");
        if (saisie.DateFacture == default)
            return Results.BadRequest("Indiquez la date de facturation.");
        if (saisie.Avancement < 0 || decimal.Round(saisie.Avancement, 2) != saisie.Avancement)
            return Results.BadRequest(
                "Indiquez un avancement positif avec au plus deux décimales."
            );
        var prive = chantier.TypeMarche == "PriveB2B";
        var autoliquidationRequise = chantier.AutoliquidationRequise == true;
        var retenueActive = chantier.RetenueActive && !chantier.RetenueParCaution;
        if (
            !prive
            && autoliquidationRequise
            && (saisie.TauxTva is not { } tauxTva || tauxTva is < 0 or > 100)
        )
            return Results.BadRequest("Indiquez un taux de TVA compris entre 0 et 100 %.");

        var simulation = new SimulationFacture(
            prive ? TypeMarche.PriveB2B : TypeMarche.PublicChorus,
            saisie.MontantHt,
            prive || autoliquidationRequise ? saisie.TauxTva : null,
            (prive || autoliquidationRequise) && saisie.MentionAutoliquidation,
            chantier.CodeServiceChorus,
            chantier.NumeroEngagement,
            retenueActive,
            retenueActive ? saisie.MontantRetenue : null
        );
        var validation = await validator.ValidateAsync(simulation, ct);
        if (!validation.IsValid)
            return Results.BadRequest(validation.Errors.First().ErrorMessage);
        if (transaction != null)
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM \"Chantiers\" WHERE \"Id\" = {id} FOR UPDATE",
                ct
            );
        var precedent = await db
            .FacturesSituations.Where(f => f.ChantierId == id && f.Conforme)
            .OrderByDescending(f => f.Id)
            .Select(f => (decimal?)f.Avancement)
            .FirstOrDefaultAsync(ct)
            ?? 0m;
        var documents = await db
            .DocumentsVigilance.Where(d =>
                d.EntrepriseId == chantier.EntrepriseId
                && d.StatutValidation == StatutsDocument.Validee
            )
            .Select(d => new
            {
                d.Type,
                d.DateEmission,
                d.DateExpiration,
            })
            .ToListAsync(ct);

        bool PieceValideLe(string type, DateOnly date) =>
            documents.Any(document =>
                document.Type == type
                && document.DateEmission <= date
                && document.DateExpiration >= date
            );

        var (dateControleVigilance, prochainControle) = EcheancesVigilance(
            chantier.MontantHt >= 5000m ? chantier.DateSignatureContrat : null,
            chantier.DateFinPrevue,
            saisie.DateFacture
        );
        var rapport = new FactureSituation
        {
            Numero = saisie.Numero?.Trim(),
            ChantierId = id,
            DateAuditUtc = DateTimeOffset.UtcNow,
            DateFacture = saisie.DateFacture,
            Avancement = saisie.Avancement,
            MontantHt = saisie.MontantHt,
            TauxTva = simulation.TauxTva,
            MentionAutoliquidation = simulation.MentionAutoliquidation,
            MontantRetenue = simulation.MontantRetenue,
            TauxRetenue = chantier.RetenueActive ? chantier.TauxRetenue : null,
            MontantContratHt = chantier.MontantHt,
            DateSignatureContrat = chantier.DateSignatureContrat,
            DateFinPrevue = chantier.DateFinPrevue,
            DateOuvertureTravaux = chantier.DateOuvertureTravaux,
            DateControleVigilance = dateControleVigilance,
            AssuranceDecennaleRequise = chantier.AssuranceDecennaleRequise,
            AutoliquidationRequise = chantier.AutoliquidationRequise,
            RetenueParCaution = chantier.RetenueParCaution,
        };

        void Bloquer(string titre, string explication, string correction) =>
            rapport.Anomalies.Add(
                new()
                {
                    Titre = titre,
                    Severite = "Bloquante",
                    Explication = explication,
                    Correction = correction,
                }
            );

        void Alerter(
            string titre,
            string explication,
            string correction,
            string severite = "À vérifier"
        ) =>
            rapport.Anomalies.Add(
                new()
                {
                    Titre = titre,
                    Severite = severite,
                    Explication = explication,
                    Correction = correction,
                }
            );

        foreach (
            var controle in AuditFacture
                .Simuler(
                    simulation,
                    chantier.TauxRetenue,
                    autoliquidationRequise,
                    chantier.TypeMarche == "PublicChorus"
                )
                .Controles.Where(c => !c.Reussi)
        )
        {
            if (controle.Titre is "Code service" or "Numéro d’engagement")
            {
                Alerter(controle.Titre, controle.Detail, controle.Detail);
                continue;
            }

            var cause = controle.Titre switch
            {
                "Taux de TVA" => $"Taux saisi de {simulation.TauxTva} %.",
                "Mention d’autoliquidation" => "Mention absente de la facture.",
                "Retenue de garantie" => $"Retenue saisie de {simulation.MontantRetenue} €.",
                _ => "Écart constaté avec le contrat renseigné.",
            };
            Bloquer(controle.Titre, cause, controle.Detail);
        }

        if (chantier.AutoliquidationRequise is null)
            Alerter(
                "Régime de TVA",
                "L’applicabilité de l’autoliquidation n’est pas renseignée au contrat.",
                "Confirmez le régime de TVA avec le donneur d’ordre avant de conclure."
            );
        if (
            chantier.TypeMarche == "PublicChorus"
            && !string.IsNullOrWhiteSpace(simulation.CodeService)
            && !string.IsNullOrWhiteSpace(simulation.NumeroEngagement)
        )
            Alerter(
                "Références Chorus Pro",
                "La présence des références ne confirme pas leur validité pour le destinataire.",
                "Confirmez le code service et le numéro d’engagement auprès du destinataire."
            );

        if (chantier.MontantHt >= 5000m)
        {
            if (chantier.DateSignatureContrat is null)
                Alerter(
                    "Contrôle URSSAF",
                    "La date de signature manque pour déterminer l’échéance du contrôle.",
                    "Renseignez la date de signature du contrat."
                );
            else if (saisie.DateFacture < chantier.DateSignatureContrat)
                Alerter(
                    "Contrôle URSSAF",
                    "La facture est antérieure à la date de signature déclarée.",
                    "Vérifiez les dates du contrat et de la facture."
                );
            else if (chantier.DateFinPrevue < saisie.DateFacture)
                Alerter(
                    "Terme du contrat",
                    "La facture est postérieure au terme prévisionnel renseigné.",
                    "Confirmez qu’un avenant ou une prolongation couvre cette facture."
                );
            else if (
                dateControleVigilance is { } echeance
                && !PieceValideLe(TypesDocument.Urssaf, echeance)
            )
                Alerter(
                    "Contrôle URSSAF",
                    $"Aucune attestation validée ne couvre l’échéance du {echeance:dd/MM/yyyy}.",
                    "Vérifiez le contrôle documentaire prévu à la signature puis tous les six mois."
                );
        }

        if (
            prochainControle is { } prochaine
            && prochaine.DayNumber - saisie.DateFacture.DayNumber <= 30
            && !PieceValideLe(TypesDocument.Urssaf, prochaine)
        )
            Alerter(
                "Échéance URSSAF",
                $"Le prochain contrôle est prévu le {prochaine:dd/MM/yyyy}.",
                $"Préparez une attestation couvrant le {prochaine:dd/MM/yyyy}.",
                "Attention"
            );
        if (chantier.AssuranceDecennaleRequise is null)
            Alerter(
                "Assurance décennale",
                "L’exigence d’assurance n’est pas renseignée dans les clauses du contrat.",
                "Confirmez si une assurance décennale est exigée pour ce lot."
            );
        else if (chantier.AssuranceDecennaleRequise == true)
        {
            if (chantier.DateOuvertureTravaux is null)
                Alerter(
                    "Assurance décennale",
                    "La date d’ouverture des travaux manque pour vérifier la période de couverture.",
                    "Renseignez la date d’ouverture du chantier."
                );
            else if (!PieceValideLe(TypesDocument.Decennale, chantier.DateOuvertureTravaux.Value))
                Alerter(
                    "Assurance décennale",
                    $"Aucune attestation validée ne couvre l’ouverture du chantier du {chantier.DateOuvertureTravaux:dd/MM/yyyy}.",
                    "Vérifiez la clause, les activités couvertes et la période de l’attestation."
                );
        }

        if (chantier.RetenueParCaution)
            Alerter(
                "Caution de substitution",
                "Le contrat indique une caution en substitution de la retenue; son justificatif n’est pas contrôlé par BatiPass.",
                "Confirmez la validité de la caution auprès du donneur d’ordre."
            );

        if (documents.Count > 0)
            Alerter(
                "Identité et authenticité des pièces",
                "La validation enregistrée est manuelle; aucune source officielle n’est interrogée pour confirmer l’identité ou l’authenticité.",
                "Confirmez ces éléments auprès de l’organisme émetteur."
            );

        var avancementProgressif = saisie.Avancement > precedent && saisie.Avancement <= 100;
        if (saisie.Avancement <= precedent)
            Alerter(
                "Avancement",
                $"Avancement déclaré de {saisie.Avancement} % pour {precedent} % déjà conformes.",
                "Les avenants, rectifications ou avoirs peuvent nécessiter une revue distincte."
            );
        else if (saisie.Avancement > 100)
            Bloquer(
                "Avancement",
                $"Avancement déclaré de {saisie.Avancement} % pour {precedent} % déjà conformes.",
                precedent == 100
                    ? "Le chantier a déjà atteint 100 %."
                    : $"Saisissez un avancement supérieur à {precedent} % et limité à 100 %."
            );
        if (new IdentiteEntreprise("Client", chantier.ClientSiret).Valider() != null)
            Alerter(
                "SIRET client",
                "Le format du SIRET du client est invalide.",
                "Vérifiez les 14 chiffres auprès du client."
            );
        else
            Alerter(
                "Identité du client",
                "Le format du SIRET est valide, mais l’existence de l’établissement n’est pas vérifiée en ligne.",
                "Confirmez l’identité du client dans l’Annuaire des entreprises."
            );
        rapport.Conforme =
            avancementProgressif
            && rapport.Anomalies.All(anomalie => anomalie.Severite != "Bloquante");
        db.FacturesSituations.Add(rapport);
        await db.SaveChangesAsync(ct);
        if (transaction != null)
            await transaction.CommitAsync(ct);
        return Results.Ok(Dto(rapport));
    }

    private static DiagnosticDto Dto(FactureSituation f) =>
        new(
            f.Id,
            f.DateAuditUtc,
            new(
                f.DateFacture,
                f.Avancement,
                f.MontantHt,
                f.TauxTva,
                f.MentionAutoliquidation,
                f.MontantRetenue,
                f.Numero
            ),
            new(
                f.MontantContratHt,
                f.DateSignatureContrat,
                f.DateFinPrevue,
                f.DateOuvertureTravaux,
                f.DateControleVigilance,
                f.TauxRetenue,
                f.RetenueParCaution,
                f.AssuranceDecennaleRequise,
                f.AutoliquidationRequise
            ),
            f.Conforme,
            f.Anomalies.OrderBy(a => a.Id)
                .Select(a => new AnomalieDto(a.Titre, a.Severite, a.Explication, a.Correction))
                .ToArray()
        );

    private static (DateOnly? Derniere, DateOnly? Prochaine) EcheancesVigilance(
        DateOnly? signature,
        DateOnly? finPrevue,
        DateOnly dateFacture
    )
    {
        if (signature is not { } debut || debut > dateFacture || dateFacture > finPrevue)
            return (null, null);
        // Conserver le jour de signature même après un mois plus court.
        var mois = (dateFacture.Year - debut.Year) * 12 + dateFacture.Month - debut.Month;
        var decalage = mois / 6 * 6;
        if (debut.AddMonths(decalage) > dateFacture)
            decalage -= 6;
        var derniere = debut.AddMonths(decalage);
        if (derniere > DateOnly.MaxValue.AddMonths(-6))
            return (derniere, null);
        var prochaine = debut.AddMonths(decalage + 6);
        return (derniere, prochaine > finPrevue ? null : prochaine);
    }
}
