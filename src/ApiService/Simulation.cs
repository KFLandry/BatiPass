using System.Globalization;
using BatiPass.Shared;
using FluentValidation;

namespace BatiPass.ApiService;

public sealed class SimulationValidator : AbstractValidator<SimulationFacture>
{
    public SimulationValidator()
    {
        RuleFor(f => f.Marche).IsInEnum().WithMessage("Choisissez un marché privé ou public.");
        RuleFor(f => f.MontantHt)
            .GreaterThan(0)
            .WithMessage("Le montant HT doit être positif.")
            .PrecisionScale(14, 2, true)
            .WithMessage("Saisissez au plus 12 chiffres et 2 décimales pour le montant HT.");
        When(
            f => f.Marche == TypeMarche.PriveB2B,
            () =>
                RuleFor(f => f.TauxTva)
                    .NotNull()
                    .WithMessage("Indiquez le taux de TVA.")
                    .InclusiveBetween(0, 100)
                    .WithMessage("Le taux de TVA doit être compris entre 0 et 100 %.")
        );
        When(
            f => f.RetenueActive,
            () =>
                RuleFor(f => f.MontantRetenue)
                    .NotNull()
                    .WithMessage("Indiquez la retenue.")
                    .GreaterThanOrEqualTo(0)
                    .WithMessage("La retenue ne peut pas être négative.")
                    .PrecisionScale(14, 2, true)
                    .WithMessage("Saisissez au plus 12 chiffres et 2 décimales pour la retenue.")
        );
        When(
            f => f.Marche == TypeMarche.PublicChorus,
            () =>
            {
                RuleFor(f => f.CodeService)
                    .MaximumLength(100)
                    .WithMessage("Le code service dépasse 100 caractères.");
                RuleFor(f => f.NumeroEngagement)
                    .MaximumLength(100)
                    .WithMessage("Le numéro d’engagement dépasse 100 caractères.");
            }
        );
    }
}

public static class AuditFacture
{
    public static readonly Regle[] Regles =
    [
        new(
            "Autoliquidation de TVA",
            "Pour un marché privé en sous-traitance B2B, le simulateur attend un taux de TVA de 0 % et la mention « Autoliquidation » sur la facture."
        ),
        new(
            "Références Chorus Pro",
            "Pour un marché public, le simulateur vérifie la présence du code service et du numéro d’engagement. Leur contenu reste à confirmer auprès du client."
        ),
        new(
            "Retenue de garantie",
            "Si la retenue est prévue, le simulateur attend 5 % du montant HT facturé, arrondis au centime le plus proche. Pour 12 000 € HT, cela représente 600 €."
        ),
    ];

    public static Rapport Simuler(SimulationFacture facture) =>
        Simuler(
            facture,
            5m,
            facture.Marche == TypeMarche.PriveB2B,
            facture.Marche == TypeMarche.PublicChorus
        );

    public static Rapport Simuler(SimulationFacture facture, decimal tauxRetenue) =>
        Simuler(
            facture,
            tauxRetenue,
            facture.Marche == TypeMarche.PriveB2B,
            facture.Marche == TypeMarche.PublicChorus
        );

    public static Rapport Simuler(
        SimulationFacture facture,
        decimal tauxRetenue,
        bool autoliquidationRequise,
        bool verifierReferencesChorus
    )
    {
        List<Controle> controles = [];
        if (autoliquidationRequise)
        {
            Verifier(
                "Taux de TVA",
                facture.TauxTva == 0,
                "Le taux est de 0 %.",
                "Indiquez un taux de 0 % pour ce scénario."
            );
            Verifier(
                "Mention d’autoliquidation",
                facture.MentionAutoliquidation,
                "Mention déclarée présente.",
                "Ajoutez la mention « Autoliquidation » sur la facture."
            );
        }
        if (facture.Marche == TypeMarche.PublicChorus && verifierReferencesChorus)
        {
            Verifier(
                "Code service",
                !string.IsNullOrWhiteSpace(facture.CodeService),
                "Code service renseigné.",
                "Renseignez le code service Chorus Pro."
            );
            Verifier(
                "Numéro d’engagement",
                !string.IsNullOrWhiteSpace(facture.NumeroEngagement),
                "Numéro d’engagement renseigné.",
                "Ajoutez le numéro d’engagement du marché."
            );
        }
        if (facture.RetenueActive)
        {
            var montant = decimal.Round(
                facture.MontantHt * tauxRetenue / 100m,
                2,
                MidpointRounding.AwayFromZero
            );
            var attendu = montant.ToString("C2", CultureInfo.GetCultureInfo("fr-FR"));
            var taux = tauxRetenue.ToString("0.##", CultureInfo.GetCultureInfo("fr-FR"));
            Verifier(
                "Retenue de garantie",
                facture.MontantRetenue == montant,
                $"La retenue correspond à {taux} % du HT ({attendu}).",
                $"Montant attendu pour {taux} % du HT : {attendu}. Corrigez la retenue puis relancez le contrôle."
            );
        }
        return new(controles.ToArray(), ["Pièces de vigilance", "Avancement du chantier", "SIRET"]);

        void Verifier(string titre, bool ok, string succes, string correction) =>
            controles.Add(new(titre, ok, ok ? succes : correction));
    }
}
