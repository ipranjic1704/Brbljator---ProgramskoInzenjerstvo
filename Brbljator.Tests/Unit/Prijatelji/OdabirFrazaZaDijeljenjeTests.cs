using Brbljator.Models;
using Brbljator.Services.Prijatelji;

namespace Brbljator.Tests.Unit.Prijatelji;

// UNIT TESTOVI za OdabirFrazaZaDijeljenje (SCRUM-79, SCRUM-80).
public class OdabirFrazaZaDijeljenjeTests
{
    private const int Primatelj = 7;

    private static Fraza Fraza(string tekst, string znacenje, int jezikId = 1, bool obrisana = false) =>
        new() { UserID = 1, JezikID = jezikId, Tekst = tekst, Znacenje = znacenje, Obrisana = obrisana };

    [Fact]
    public void Pripremi_NovaFraza_KopiraSeNaPrimatelja()
    {
        var izvjestaj = OdabirFrazaZaDijeljenje.Pripremi(
            Primatelj, [Fraza("hola", "bok")], []);

        var kopija = Assert.Single(izvjestaj.Kopije);
        Assert.Equal(Primatelj, kopija.UserID);
        Assert.Equal("hola", kopija.Tekst);
        Assert.Equal("bok", kopija.Znacenje);
        Assert.Equal(1, izvjestaj.Kopirano);
        Assert.False(kopija.Obrisana);
    }

    [Fact]
    public void Pripremi_NePreuzimaIdNitiVlasnistvoIzvornika()
    {
        var izvorna = Fraza("hola", "bok");
        izvorna.FrazaID = 42;

        var kopija = Assert.Single(OdabirFrazaZaDijeljenje.Pripremi(Primatelj, [izvorna], []).Kopije);

        Assert.Equal(0, kopija.FrazaID);
        Assert.NotSame(izvorna, kopija);
        Assert.Equal(1, izvorna.UserID);
    }

    [Fact]
    public void Pripremi_PrimateljVecImaFrazu_PreskaceJu()
    {
        var izvjestaj = OdabirFrazaZaDijeljenje.Pripremi(
            Primatelj, [Fraza("Hola", " Bok ")], [Fraza("hola", "bok")]);

        Assert.Empty(izvjestaj.Kopije);
        Assert.Equal(1, izvjestaj.PreskoceniDuplikati);
    }

    [Fact]
    public void Pripremi_IstaFrazaNaDrugomJeziku_NijeDuplikat()
    {
        var izvjestaj = OdabirFrazaZaDijeljenje.Pripremi(
            Primatelj, [Fraza("no", "ne", jezikId: 2)], [Fraza("no", "ne", jezikId: 1)]);

        Assert.Equal(1, izvjestaj.Kopirano);
    }

    [Fact]
    public void Pripremi_DuplikatUnutarOdabira_KopiraSeSamoJednom()
    {
        var izvjestaj = OdabirFrazaZaDijeljenje.Pripremi(
            Primatelj, [Fraza("hola", "bok"), Fraza("hola", "bok")], []);

        Assert.Equal(1, izvjestaj.Kopirano);
        Assert.Equal(1, izvjestaj.PreskoceniDuplikati);
    }

    [Fact]
    public void Pripremi_ObrisanaFraza_NeDijeliSe()
    {
        var izvjestaj = OdabirFrazaZaDijeljenje.Pripremi(
            Primatelj, [Fraza("hola", "bok", obrisana: true)], []);

        Assert.Empty(izvjestaj.Kopije);
        Assert.Equal(1, izvjestaj.PreskoceneObrisane);
        Assert.Equal(0, izvjestaj.PreskoceniDuplikati);
    }

    [Fact]
    public void Pripremi_PraznOdabir_VracaPrazanIzvjestaj()
    {
        var izvjestaj = OdabirFrazaZaDijeljenje.Pripremi(Primatelj, [], [Fraza("hola", "bok")]);

        Assert.Equal(0, izvjestaj.Kopirano);
        Assert.Equal(0, izvjestaj.PreskoceniDuplikati);
        Assert.Equal(0, izvjestaj.PreskoceneObrisane);
    }

    [Fact]
    public void Pripremi_CuvaSituacijuIMicePraznine()
    {
        var izvorna = Fraza("  hola  ", "  bok  ");
        izvorna.Situacija = "trgovina";

        var kopija = Assert.Single(OdabirFrazaZaDijeljenje.Pripremi(Primatelj, [izvorna], []).Kopije);

        Assert.Equal("hola", kopija.Tekst);
        Assert.Equal("bok", kopija.Znacenje);
        Assert.Equal("trgovina", kopija.Situacija);
    }
}
