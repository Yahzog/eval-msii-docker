using TpApi;
using Xunit;

namespace TpApi.Tests;

public class TitreUtilsTests
{
    [Fact]
    public void Normalise_Les_Espaces()
    {
        Assert.Equal("faire le TP - ERREUR VOLONTAIRE", TitreUtils.Normaliser("  faire   le TP  "));
    }

    [Fact]
    public void Refuse_Un_Titre_Vide()
    {
        Assert.Throws<ArgumentException>(() => TitreUtils.Normaliser("   "));
    }
}
