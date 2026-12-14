using Brbljator.Models;
using Brbljator.Services.Postavke;

namespace Brbljator.Tests.Unit.Postavke;

// UNIT TESTOVI SINGLETONA PostavkeBrbljatora (čita appsettings.json iz mape izlaza, bez lažnih objekata)
public class PostavkeBrbljatoraTests
{
    [Fact]
    public void Instance_UvijekVracaIstuInstancu()
    {
        Assert.Same(PostavkeBrbljatora.Instance, PostavkeBrbljatora.Instance);
    }

    [Fact]
    public void Instance_VrijednostiIzAppsettings()
    {
        var p = PostavkeBrbljatora.Instance;

        Assert.Equal(300, p.MaksDuljinaTeksta);
        Assert.Equal(10, p.ZadaniBrojPitanja);
        Assert.Equal(20, p.NajvisePitanja);
        Assert.Equal(4, p.BrojOpcijaAbcd);
    }
}

// UNIT TESTOVI jednostavnih modela: zadane vrijednosti i čista logika
public class ModeliTests
{
    [Theory]
    [InlineData("  Hello, World!  ", "hello, world")]
    [InlineData("a   b\tc", "a b c")]
    [InlineData("čaj.", "čaj")]           // dijakritici ostaju, interpunkcija na kraju se briše
    [InlineData("Kraj?!", "kraj")]
    [InlineData("", "")]
    public void Kviz_Normaliziraj(string ulaz, string ocekivano) =>
        Assert.Equal(ocekivano, Kviz.Normaliziraj(ulaz));

    [Fact]
    public void Fraza_ZadaneVrijednosti()
    {
        var f = new Fraza();

        Assert.Equal("", f.Tekst);
        Assert.Equal("", f.Znacenje);
        Assert.Null(f.Situacija);
        Assert.False(f.Obrisana);
        Assert.True((DateTime.UtcNow - f.DatumUnosa).TotalSeconds < 5);
    }

    [Fact]
    public void Korisnik_ZadaneVrijednostiIKolekcija()
    {
        var k = new Korisnik();

        Assert.Equal("", k.KorisnickoIme);
        Assert.False(k.IsAdmin);
        Assert.False(k.Blokiran);
        Assert.Empty(k.Fraze);
    }

    [Fact]
    public void Jezik_ZadaneVrijednostiIKolekcija()
    {
        var j = new Jezik();

        Assert.Equal("", j.Naziv);
        Assert.Empty(j.Fraze);
    }

    [Fact]
    public void Kviz_ZadaneVrijednosti()
    {
        var k = new Kviz();

        Assert.Null(k.DatumZavrsetka);
        Assert.Empty(k.Pitanja);
        Assert.Equal(TipKviza.FlipCard, k.Tip);
    }

    [Fact]
    public void KvizFraza_NeodgovorenoJeNull()
    {
        var kf = new KvizFraza();

        Assert.Null(kf.Tocno);
        Assert.Null(kf.Odgovor);
    }

    [Fact]
    public void NizUcenja_ZadaneVrijednosti()
    {
        var n = new NizUcenja();

        Assert.Equal(0, n.TrenutniNiz);
        Assert.Equal(0, n.NajduljiNiz);
        Assert.Equal(default, n.ZadnjiDan);
    }

    [Fact]
    public void Statistika_ZadaneVrijednosti()
    {
        var s = new Statistika();

        Assert.Equal(0, s.BrojKvizova);
        Assert.Equal(0, s.BrojPitanja);
        Assert.Equal(0, s.BrojTocnih);
    }
}
