using System.Text.Json.Serialization;

namespace BatiPass.Shared;

[JsonConverter(typeof(JsonStringEnumConverter<TypeMarche>))]
public enum TypeMarche
{
    PriveB2B = 1,
    PublicChorus = 2,
}

public record SimulationFacture(
    TypeMarche Marche,
    decimal MontantHt,
    decimal? TauxTva = null,
    bool MentionAutoliquidation = false,
    string? CodeService = null,
    string? NumeroEngagement = null,
    bool RetenueActive = false,
    decimal? MontantRetenue = null
);

public record Regle(string Titre, string Description);

public record Controle(string Titre, bool Reussi, string Detail);

public record Rapport(Controle[] Controles, string[] NonVerifies);
