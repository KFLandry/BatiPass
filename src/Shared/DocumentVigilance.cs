namespace BatiPass.Shared;

public static class TypesDocument
{
    public const string Urssaf = "URSSAF";
    public const string Kbis = "Kbis";
    public const string Decennale = "Decennale";
    public const string Cibtp = "CIBTP";

    public static IReadOnlyList<string> Tous { get; } =
        Array.AsReadOnly(new[] { Urssaf, Kbis, Decennale, Cibtp });

    public static bool EstValide(string? type) => type is Urssaf or Kbis or Decennale or Cibtp;
}

public static class StatutsDocument
{
    public const string EnAttente = "EnAttente";
    public const string Validee = "Validee";
    public const string Refusee = "Refusee";
}

public static class LimitesDocument
{
    public const long TailleMaximaleFichier = 10 * 1024 * 1024;
}

public enum EtatEcheance
{
    Valide,
    A_Renouveler,
    Expire,
}

public static class CalculEcheanceDocument
{
    public static (EtatEcheance Etat, int Jours) Evaluer(DateOnly expiration, DateOnly aujourdHui)
    {
        var jours = expiration.DayNumber - aujourdHui.DayNumber;
        var etat =
            jours < 0 ? EtatEcheance.Expire
            : jours < 30 ? EtatEcheance.A_Renouveler
            : EtatEcheance.Valide;
        return (etat, jours);
    }
}

public sealed record DocumentVigilanceDto(
    Guid Id,
    string Type,
    string Reference,
    DateOnly DateEmission,
    DateOnly DateExpiration,
    string StatutValidation,
    string? MotifRefus,
    DateTimeOffset DateDepotUtc,
    Guid? RemplaceDocumentId,
    EtatEcheance EtatEcheance,
    int JoursAvantExpiration
);

public sealed record DecisionDocumentDto(bool Approuver, string? Motif);

public sealed record DocumentAdminDto(
    Guid Id,
    Guid EntrepriseId,
    string RaisonSociale,
    string Type,
    string Reference,
    DateOnly DateEmission,
    DateOnly DateExpiration,
    DateTimeOffset DateDepotUtc,
    EtatEcheance EtatEcheance,
    int JoursAvantExpiration
);
