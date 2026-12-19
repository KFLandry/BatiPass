namespace BatiPass.Shared;

public sealed record FicheEntreprise(
    string RaisonSociale,
    string Siret,
    string Metier,
    string EmailContact
);
