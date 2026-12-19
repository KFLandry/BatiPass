using BatiPass.Shared;

namespace BatiPass.ApiService.Data;

public sealed class DocumentVigilance
{
    public Guid Id { get; set; }

    public Guid EntrepriseId { get; set; }

    public required string Type { get; set; }

    public required string Reference { get; set; }

    public DateOnly DateEmission { get; set; }

    public DateOnly DateExpiration { get; set; }

    public required string CleStockage { get; set; }

    public string StatutValidation { get; set; } = StatutsDocument.EnAttente;

    public string? MotifRefus { get; set; }

    public DateTimeOffset DateDepotUtc { get; set; }

    public DateTimeOffset? DateDecisionUtc { get; set; }

    public Guid? RemplaceDocumentId { get; set; }

    public Entreprise? Entreprise { get; set; }

    public DocumentVigilance? DocumentPrecedent { get; set; }
}
