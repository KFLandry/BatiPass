using BatiPass.ApiService;
using BatiPass.Shared;

namespace BatiPass.Tests;

public class SimulationTests
{
    private static readonly SimulationFacture Prive = new(TypeMarche.PriveB2B, 12000m, 0, true);

    [Fact]
    public void CorrigerLaRetenueSupprimeLaSeuleAnomalie()
    {
        var facture = Prive with { RetenueActive = true, MontantRetenue = 500 };
        var erreur = Assert.Single(AuditFacture.Simuler(facture).Controles, c => !c.Reussi);
        Assert.Contains("600,00", erreur.Detail);
        var corrige = AuditFacture.Simuler(facture with { MontantRetenue = 600 });
        Assert.All(corrige.Controles, c => Assert.True(c.Reussi));
        Assert.Equal(3, corrige.NonVerifies.Length);
    }

    [Fact]
    public void ArronditLeDemiCentimeVersLeHaut()
    {
        var facture = Prive with
        {
            MontantHt = 10.10m,
            RetenueActive = true,
            MontantRetenue = 0.51m,
        };
        Assert.All(AuditFacture.Simuler(facture).Controles, c => Assert.True(c.Reussi));
    }

    [Theory]
    [InlineData(3, 360)]
    [InlineData(5, 600)]
    public void LaRetenueDuDiagnosticPeutSuivreLeTauxDuContrat(decimal taux, decimal attendu)
    {
        var facture = Prive with { RetenueActive = true, MontantRetenue = attendu };
        var rapport = AuditFacture.Simuler(facture, taux);
        Assert.All(rapport.Controles, controle => Assert.True(controle.Reussi));
    }

    [Fact]
    public void SansClauseDeRetenueLeDiagnosticNeComparePasDeRetenue()
    {
        var facture = Prive with { MontantRetenue = 500 };
        Assert.DoesNotContain(AuditFacture.Simuler(facture).Controles, controle =>
            controle.Titre == "Retenue de garantie"
        );
    }

    [Fact]
    public void LePriveControleTauxEtMentionIndependamment()
    {
        var facture = Prive with { TauxTva = 20, MentionAutoliquidation = false };
        Assert.All(AuditFacture.Simuler(facture).Controles, c => Assert.False(c.Reussi));
        Assert.Single(AuditFacture.Simuler(facture with { TauxTva = 0 }).Controles, c => !c.Reussi);
    }

    [Fact]
    public void LePublicIgnoreLaTvaEtDemandeLesDeuxReferences()
    {
        var facture = new SimulationFacture(TypeMarche.PublicChorus, 500, CodeService: " ");
        Assert.True(new SimulationValidator().Validate(facture).IsValid);
        var rapport = AuditFacture.Simuler(facture);
        Assert.Equal(2, rapport.Controles.Length);
        Assert.All(rapport.Controles, c => Assert.False(c.Reussi));
        var corrige = facture with { CodeService = "A", NumeroEngagement = "E" };
        Assert.All(AuditFacture.Simuler(corrige).Controles, c => Assert.True(c.Reussi));
    }

    [Fact]
    public void UneRequeteSansMarcheNeDoitPasDeclencherUnAuditPrive()
    {
        var facture = System.Text.Json.JsonSerializer.Deserialize<SimulationFacture>(
            """{"MontantHt": 500, "TauxTva": 0}"""
        );
        var erreurs = new SimulationValidator().Validate(facture!).Errors;
        Assert.Contains(erreurs, e => e.PropertyName == nameof(SimulationFacture.Marche));
    }

    [Fact]
    public void LesErreursDeSaisiePrecedentLeControleMetier()
    {
        var validator = new SimulationValidator();
        Assert.False(validator.Validate(Prive with { MontantHt = 0 }).IsValid);
        Assert.False(validator.Validate(Prive with { MontantHt = 1.555m }).IsValid);
        Assert.False(validator.Validate(Prive with { TauxTva = null }).IsValid);
        Assert.False(validator.Validate(Prive with { RetenueActive = true }).IsValid);
        Assert.False(
            validator.Validate(Prive with { RetenueActive = true, MontantRetenue = -5 }).IsValid
        );
        Assert.True(validator.Validate(Prive with { TauxTva = 20 }).IsValid);
    }
}
