namespace BatiPass.Shared;

public sealed record SituationSaisie(
    DateOnly DateFacture,
    decimal Avancement,
    decimal MontantHt,
    decimal? TauxTva,
    bool MentionAutoliquidation,
    decimal? MontantRetenue,
    string? Numero = null
);

public sealed record AnomalieDto(
    string Titre,
    string Severite,
    string Explication,
    string Correction
);

public sealed record DiagnosticDto(
    long Id,
    DateTimeOffset DateAuditUtc,
    SituationSaisie Situation,
    ContexteAuditDto Contexte,
    bool Conforme,
    AnomalieDto[] Anomalies
);

public sealed record ContexteAuditDto(
    decimal? MontantContratHt,
    DateOnly? DateSignatureContrat,
    DateOnly? DateFinPrevue,
    DateOnly? DateOuvertureTravaux,
    DateOnly? DateControleVigilance,
    decimal? TauxRetenue,
    bool? RetenueParCaution,
    bool? AssuranceDecennaleRequise,
    bool? AutoliquidationRequise
);

public sealed record SyntheseChantierDto(
    FicheEntreprise Entreprise,
    ChantierDto Chantier,
    SynthesePieceDto[] Pieces
);

public sealed record SynthesePieceDto(
    string Type,
    string Etat,
    string? Reference,
    DateOnly? DateExpiration
);
