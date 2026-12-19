using BatiPass.Shared;

namespace BatiPass.Tests;

public class IdentiteEntrepriseTests
{
    [Theory]
    [InlineData("914 820 352 00013")]
    [InlineData("914\u00a0820\u202f352 00013")]
    [InlineData("91482035200013")]
    public void AccepteLeSiretDesJustificatifs(string numero)
    {
        var identite = new IdentiteEntreprise(" K.M. ÉLECTRICITÉ SARL ", numero).Normaliser();
        Assert.Null(identite.Valider());
        Assert.Equal("91482035200013", identite.Siret);
        Assert.Equal("K.M. ÉLECTRICITÉ SARL", identite.RaisonSociale);
    }

    [Theory]
    [InlineData("   ", "91482035200013")]
    [InlineData("Exemple", "91482035200014")]
    [InlineData("Exemple", "9148203520001")]
    [InlineData("Exemple", "9148203520001X")]
    [InlineData("Exemple", "00000000000000")]
    public void RefuseUneIdentiteInvalide(string nom, string numero)
    {
        Assert.NotNull(new IdentiteEntreprise(nom, numero).Normaliser().Valider());
    }
}
