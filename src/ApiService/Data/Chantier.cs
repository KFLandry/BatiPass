namespace BatiPass.ApiService.Data;

public sealed class Chantier
{
    public Guid Id { get; set; }

    public Guid EntrepriseId { get; set; }

    public required string Nom { get; set; }

    public required string ClientNom { get; set; }

    public required string ClientSiret { get; set; }

    public required string TypeMarche { get; set; }

    public decimal MontantHt { get; set; }

    public bool RetenueActive { get; set; }

    public decimal TauxRetenue { get; set; }

    public DateOnly? DateSignatureContrat { get; set; }

    public DateOnly? DateFinPrevue { get; set; }

    public DateOnly? DateOuvertureTravaux { get; set; }

    public bool? AssuranceDecennaleRequise { get; set; }

    public bool? AutoliquidationRequise { get; set; }

    public bool RetenueParCaution { get; set; }

    public string? CodeServiceChorus { get; set; }

    public string? NumeroEngagement { get; set; }

    public Entreprise? Entreprise { get; set; }
}
