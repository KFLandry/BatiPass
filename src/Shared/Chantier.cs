namespace BatiPass.Shared;

public sealed record ChantierDto(
    Guid Id,
    string Nom,
    string ClientNom,
    string ClientSiret,
    string TypeMarche,
    decimal MontantHt,
    bool RetenueActive,
    decimal TauxRetenue,
    string? CodeServiceChorus,
    string? NumeroEngagement,
    DateOnly? DateSignatureContrat = null,
    DateOnly? DateFinPrevue = null,
    DateOnly? DateOuvertureTravaux = null,
    bool? AssuranceDecennaleRequise = null,
    bool? AutoliquidationRequise = null,
    bool RetenueParCaution = false
);

public sealed record ChantierSaisie(
    string Nom,
    string ClientNom,
    string ClientSiret,
    string TypeMarche,
    decimal MontantHt,
    bool RetenueActive,
    decimal TauxRetenue,
    string? CodeServiceChorus,
    string? NumeroEngagement,
    DateOnly? DateSignatureContrat = null,
    DateOnly? DateFinPrevue = null,
    DateOnly? DateOuvertureTravaux = null,
    bool? AssuranceDecennaleRequise = null,
    bool? AutoliquidationRequise = null,
    bool RetenueParCaution = false
)
{
    public ChantierSaisie Normaliser() =>
        this with
        {
            Nom = Nom?.Trim() ?? "",
            ClientNom = ClientNom?.Trim() ?? "",
            ClientSiret = ClientSiret?.Replace(" ", "").Replace("\u00a0", "").Replace("\u202f", "")
                ?? "",
            CodeServiceChorus = CodeServiceChorus?.Trim(),
            NumeroEngagement = NumeroEngagement?.Trim(),
        };

    public string? Valider()
    {
        if (string.IsNullOrWhiteSpace(Nom) || Nom.Length > 160)
            return "Le nom du chantier doit contenir de 1 à 160 caractères.";
        if (string.IsNullOrWhiteSpace(ClientNom) || ClientNom.Length > 200)
            return "Le nom du client doit contenir de 1 à 200 caractères.";
        if (new IdentiteEntreprise("Client", ClientSiret).Normaliser().Valider() is not null)
            return "Le SIRET du client est invalide.";
        if (TypeMarche is not ("PriveB2B" or "PublicChorus"))
            return "Choisissez un marché privé ou public.";
        if (MontantHt <= 0 || decimal.Round(MontantHt, 2) != MontantHt)
            return "Le montant HT doit être positif et comporter au plus deux décimales.";
        if (TauxRetenue is < 0 or > 5 || decimal.Round(TauxRetenue, 2) != TauxRetenue)
            return "Le taux de retenue doit être compris entre 0 et 5 %.";
        if (DateSignatureContrat is not null && DateFinPrevue < DateSignatureContrat)
            return "La fin prévue ne peut pas précéder la signature du contrat.";
        if (RetenueParCaution && !RetenueActive)
            return "La caution de substitution nécessite une clause de retenue au contrat.";
        if (CodeServiceChorus?.Length > 100 || NumeroEngagement?.Length > 100)
            return "Les références Chorus sont limitées à 100 caractères.";

        return null;
    }
}
