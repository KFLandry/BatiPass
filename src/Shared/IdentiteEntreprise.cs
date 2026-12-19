namespace BatiPass.Shared;

public sealed record IdentiteEntreprise(string RaisonSociale, string Siret)
{
    public IdentiteEntreprise Normaliser() =>
        new(
            RaisonSociale?.Trim() ?? "",
            Siret?.Replace(" ", "").Replace("\u00a0", "").Replace("\u202f", "") ?? ""
        );

    public string? Valider()
    {
        if (string.IsNullOrWhiteSpace(RaisonSociale) || RaisonSociale.Length > 200)
            return "Indiquez une raison sociale de 1 à 200 caractères.";
        if (Siret.Length != 14 || !Siret.All(char.IsAsciiDigit))
            return "Le SIRET doit contenir 14 chiffres.";

        var somme = 0;
        for (var i = 0; i < Siret.Length; i++)
        {
            int chiffre = Siret[i] - '0';
            if (i % 2 == 0)
                chiffre *= 2;
            somme += chiffre > 9 ? chiffre - 9 : chiffre;
        }

        return somme > 0 && somme % 10 == 0
            ? null
            : "Le SIRET est invalide. Vérifiez les chiffres saisis.";
    }
}
