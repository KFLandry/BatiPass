namespace BatiPass.ApiService.Data;

public sealed class FactureSituation
{
    public long Id { get; set; }
    public Guid ChantierId { get; set; }
    public DateTimeOffset DateAuditUtc { get; set; }
    public string? Numero { get; set; }
    public DateOnly DateFacture { get; set; }
    public decimal Avancement { get; set; }
    public decimal MontantHt { get; set; }
    public decimal? TauxTva { get; set; }
    public bool MentionAutoliquidation { get; set; }
    public decimal? MontantRetenue { get; set; }
    public decimal? TauxRetenue { get; set; }
    public decimal? MontantContratHt { get; set; }
    public DateOnly? DateSignatureContrat { get; set; }
    public DateOnly? DateFinPrevue { get; set; }
    public DateOnly? DateOuvertureTravaux { get; set; }
    public DateOnly? DateControleVigilance { get; set; }
    public bool? AssuranceDecennaleRequise { get; set; }
    public bool? AutoliquidationRequise { get; set; }
    public bool? RetenueParCaution { get; set; }
    public bool Conforme { get; set; }
    public List<AnomalieAudit> Anomalies { get; set; } = [];
}

public sealed class AnomalieAudit
{
    public long Id { get; set; }
    public long FactureSituationId { get; set; }
    public required string Titre { get; set; }
    public required string Severite { get; set; }
    public required string Explication { get; set; }
    public required string Correction { get; set; }
}
