using Brbljator.Services.Natjecanja;

namespace Brbljator.Tests.Unit.Natjecanja;

// UNIT TESTOVI za RangListu (SCRUM-81, SCRUM-82).
public class RangListaTests
{
    private static RezultatSudionika Sudionik(
        int id, string ime, int tocnih, int pitanja = 10, int sekundi = 60) =>
        new(id, ime, tocnih, pitanja, TimeSpan.FromSeconds(sekundi));

    [Theory]
    [InlineData(8, 10, 80.0)]
    [InlineData(1, 3, 33.3)]
    [InlineData(0, 10, 0.0)]
    [InlineData(5, 0, 0.0)]
    public void Postotak_ZaokruzujeNaJednuDecimaluIBezDijeljenjaSNulom(
        int tocnih, int pitanja, double ocekivano) =>
        Assert.Equal(ocekivano, RangLista.Postotak(tocnih, pitanja));

    [Fact]
    public void Poredaj_SortiraPoBrojuTocnihSilazno()
    {
        var lista = RangLista.Poredaj([
            Sudionik(1, "ana", 5),
            Sudionik(2, "marko", 9),
            Sudionik(3, "iva", 7)
        ]);

        Assert.Equal([2, 3, 1], lista.Select(m => m.UserID));
        Assert.Equal([1, 2, 3], lista.Select(m => m.Mjesto));
    }

    [Fact]
    public void Poredaj_IstiBrojTocnih_BrzeVrijemeJeIspred()
    {
        var lista = RangLista.Poredaj([
            Sudionik(1, "ana", 8, sekundi: 90),
            Sudionik(2, "marko", 8, sekundi: 45)
        ]);

        Assert.Equal([2, 1], lista.Select(m => m.UserID));
        Assert.Equal([1, 2], lista.Select(m => m.Mjesto));
    }

    [Fact]
    public void Poredaj_PotpunoIzjednaceni_DijeleMjestoISljedeciGaPreskace()
    {
        var lista = RangLista.Poredaj([
            Sudionik(1, "ana", 8, sekundi: 60),
            Sudionik(2, "marko", 8, sekundi: 60),
            Sudionik(3, "iva", 4)
        ]);

        Assert.Equal([1, 1, 3], lista.Select(m => m.Mjesto));
    }

    [Fact]
    public void Poredaj_IzjednaceniSeSortirajuAbecedno()
    {
        var lista = RangLista.Poredaj([
            Sudionik(1, "Marko", 8, sekundi: 60),
            Sudionik(2, "ana", 8, sekundi: 60)
        ]);

        Assert.Equal(["ana", "Marko"], lista.Select(m => m.KorisnickoIme));
    }

    [Fact]
    public void Poredaj_IstiUlazRazlicitimRedom_DajeIstiPoredak()
    {
        RezultatSudionika[] sudionici = [
            Sudionik(1, "ana", 8, sekundi: 60),
            Sudionik(2, "marko", 8, sekundi: 60),
            Sudionik(3, "iva", 9)
        ];

        var prvi = RangLista.Poredaj(sudionici).Select(m => m.UserID);
        var drugi = RangLista.Poredaj(sudionici.Reverse()).Select(m => m.UserID);

        Assert.Equal(prvi, drugi);
    }

    [Fact]
    public void Poredaj_RacunaPostotakZaSvakogSudionika()
    {
        var lista = RangLista.Poredaj([Sudionik(1, "ana", 7, pitanja: 10)]);

        Assert.Equal(70.0, Assert.Single(lista).Postotak);
    }

    [Fact]
    public void Poredaj_BezSudionika_VracaPraznuListu() =>
        Assert.Empty(RangLista.Poredaj([]));
}
