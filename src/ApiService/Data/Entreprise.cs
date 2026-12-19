namespace BatiPass.ApiService.Data;

public sealed class Entreprise
{
    public Guid Id { get; set; }

    public required string ProprietaireSub { get; set; }

    public required string RaisonSociale { get; set; }

    public required string Siret { get; set; }

    public required string Metier { get; set; }

    public required string EmailContact { get; set; }

    public ICollection<DocumentVigilance> DocumentsVigilance { get; } = [];
}
