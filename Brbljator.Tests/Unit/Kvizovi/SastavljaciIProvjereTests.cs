using Brbljator.Models;
using Brbljator.Services.Kvizovi;
using NSubstitute;

namespace Brbljator.Tests.Unit.Kvizovi;

// UNIT TESTOVI: sastavljači (Factory Method), provjere odgovora (Strategy-like) i strategije odabira.
// Ove klase nemaju vanjske ovisnosti osim baze kod OdabirPoGreskama, koja je zamijenjena lažnim objektom.
public class SastavljaciTests
{
    private static Fraza F(int id, string tekst, string znacenje) =>
        new() { FrazaID = id, UserID = 7, JezikID = 1, Tekst = tekst, Znacenje = znacenje };

    private static readonly List<Fraza> Pet =
    [
        F(1, "dog", "pas"), F(2, "cat", "mačka"), F(3, "bird", "ptica"), F(4, "fish", "riba"), F(5, "pig", "svinja")
    ];

    [Fact]
    public void Sastavi_PraznoFrazaVracaGresku()
    {
        var rezultat = new FlipCardSastavljac().Sastavi([], [], null);

        Assert.Equal("Nemate nijednu frazu za odabrani jezik.", rezultat.Greska);
        Assert.Empty(rezultat.Pitanja);
    }

    [Fact]
    public void Sastavi_FlipCard_ZadaniBrojPitanjaIZnacenjeUnaprijed()
    {
        var rezultat = new FlipCardSastavljac().Sastavi(Pet, Pet, null);

        Assert.Null(rezultat.Greska);
        Assert.Equal(5, rezultat.Pitanja.Count);   // zadano 10, ali ima samo 5 fraza
        Assert.All(rezultat.Pitanja, p => Assert.NotNull(p.Znacenje));
        Assert.All(rezultat.Pitanja, p => Assert.Null(p.Opcije));
        Assert.Null(rezultat.Ponudjeni);
    }

    [Fact]
    public void Sastavi_BrojSeStegnuUnutarGranica()
    {
        // Traženih 0 -> najmanje 1 pitanje
        Assert.Single(new FlipCardSastavljac().Sastavi(Pet, Pet, 0).Pitanja);
        // Traženih 1000 -> najviše 20 (NajvisePitanja), ali ovdje ima samo 5
        Assert.Equal(5, new FlipCardSastavljac().Sastavi(Pet, Pet, 1000).Pitanja.Count);
    }

    [Fact]
    public void Sastavi_IstiTekstSePojavljujeNajvise_Jednom()
    {
        var duplikati = new List<Fraza> { F(1, "dog", "pas"), F(2, "Dog", "pseto"), F(3, "cat", "mačka") };

        var rezultat = new FlipCardSastavljac().Sastavi(duplikati, duplikati, 10);

        Assert.Equal(2, rezultat.Pitanja.Count);
    }

    [Fact]
    public void Upisivanje_NePokazujeZnacenje()
    {
        var rezultat = new UpisivanjeSastavljac().Sastavi(Pet, Pet, 2);

        Assert.Equal(2, rezultat.Pitanja.Count);
        Assert.All(rezultat.Pitanja, p => Assert.Null(p.Znacenje));
    }

    [Fact]
    public void Abcd_ImaTocanIVisePogresnihOdgovora()
    {
        var rezultat = new AbcdSastavljac().Sastavi(Pet, Pet, 3);

        Assert.Equal(3, rezultat.Pitanja.Count);
        foreach (var pitanje in rezultat.Pitanja)
        {
            Assert.Equal(4, pitanje.Opcije!.Length);
            Assert.Contains(pitanje.Opcije, o => o == Pet.Single(f => f.FrazaID == pitanje.FrazaId).Znacenje);
        }
    }

    [Fact]
    public void Abcd_PremaloRazlicitihPrijevoda_VracaPorukuSaBrojemOpcija()
    {
        var malo = new List<Fraza> { F(1, "dog", "pas"), F(2, "cat", "pas") };

        var rezultat = new AbcdSastavljac().Sastavi(malo, malo, null);

        Assert.Equal("Za ABCD kviz trebaju barem 4 fraze s različitim prijevodima.", rezultat.Greska);
    }

    [Fact]
    public void Abcd_DrugiPrijevodiIsteFraze_NisuNetocniOdgovori()
    {
        var fraze = new List<Fraza>
        {
            F(1, "dog", "pas"), F(2, "dog", "pseto"), F(3, "cat", "mačka"), F(4, "bird", "ptica"), F(5, "fish", "riba")
        };

        var rezultat = new AbcdSastavljac().Sastavi(fraze, fraze.Where(f => f.Tekst == "dog").Concat(fraze), 5);
        var pitanjeZaDog = rezultat.Pitanja.Single(p => p.Tekst == "dog");

        Assert.DoesNotContain("pseto", pitanjeZaDog.Opcije!.Where(o => o != "pas"));
    }

    [Fact]
    public void Povezivanje_NajmanjeDvijePitanjaIPonudjeniIzmijesani()
    {
        var rezultat = new PovezivanjeSastavljac().Sastavi(Pet, Pet, 5);

        Assert.Equal(5, rezultat.Pitanja.Count);
        Assert.Equal(5, rezultat.Ponudjeni!.Length);
        Assert.Equal(Pet.Select(f => f.Znacenje).OrderBy(z => z).ToArray(), rezultat.Ponudjeni.OrderBy(z => z).ToArray());
    }

    [Fact]
    public void Povezivanje_PremaloPrijevodaVracaGresku()
    {
        var jedan = new List<Fraza> { F(1, "dog", "pas") };

        Assert.Equal("Za povezivanje trebaju barem 2 fraze s različitim prijevodima.",
            new PovezivanjeSastavljac().Sastavi(jedan, jedan, null).Greska);
    }

    [Fact]
    public void Mijesalica_VracaSveElementeIstogBroja()
    {
        var izvor = Enumerable.Range(1, 50).ToList();

        var izmijesano = Mijesalica.Promijesaj(izvor);

        Assert.Equal(izvor.OrderBy(x => x), izmijesano.OrderBy(x => x));
    }
}

public class ProvjeraOdgovoraTests
{
    private static readonly IReadOnlyCollection<string> Prihvaceni = ["pas", "pseto"];

    [Theory]
    [InlineData(TipKviza.FlipCard, true)]
    [InlineData(TipKviza.Abcd, false)]
    [InlineData(TipKviza.Upisivanje, false)]
    [InlineData(TipKviza.Povezivanje, false)]
    public void ProvjeraSamoprocjene_PodrzavaSamoFlipCard(TipKviza tip, bool ocekivano) =>
        Assert.Equal(ocekivano, new ProvjeraSamoprocjene().Podrzava(tip));

    [Fact]
    public void ProvjeraSamoprocjene_OznakaZnamSeVraca()
    {
        var provjera = new ProvjeraSamoprocjene();

        Assert.True(provjera.Provjeri(new OdgovorZahtjev(1, null, true), Prihvaceni).Tocno);
        Assert.False(provjera.Provjeri(new OdgovorZahtjev(1, null, false), Prihvaceni).Tocno);
    }

    [Fact]
    public void ProvjeraSamoprocjene_BezOznake_JeGreska()
    {
        var rezultat = new ProvjeraSamoprocjene().Provjeri(new OdgovorZahtjev(1, null, null), Prihvaceni);

        Assert.Equal("Označite znate li frazu.", rezultat.Greska);
    }

    [Theory]
    [InlineData(TipKviza.Abcd, true)]
    [InlineData(TipKviza.Upisivanje, true)]
    [InlineData(TipKviza.Povezivanje, true)]
    [InlineData(TipKviza.FlipCard, false)]
    public void ProvjeraTeksta_PodrzavaOstaleTipove(TipKviza tip, bool ocekivano) =>
        Assert.Equal(ocekivano, new ProvjeraTeksta().Podrzava(tip));

    [Theory]
    [InlineData("pas", true)]
    [InlineData("  PAS!  ", true)]       // razmaci, velika slova, interpunkcija na kraju
    [InlineData("pseto", true)]         // drugi prihvaćeni prijevod
    [InlineData("pasa", false)]
    [InlineData("pás", false)]          // dijakritici se razlikuju
    public void ProvjeraTeksta_UspoređujeNormaliziraniOdgovor(string odgovor, bool ocekivano)
    {
        var rezultat = new ProvjeraTeksta().Provjeri(new OdgovorZahtjev(1, odgovor, null), Prihvaceni);

        Assert.Null(rezultat.Greska);
        Assert.Equal(ocekivano, rezultat.Tocno);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void ProvjeraTeksta_PrazanOdgovor_JeGreska(string? odgovor)
    {
        var rezultat = new ProvjeraTeksta().Provjeri(new OdgovorZahtjev(1, odgovor, null), Prihvaceni);

        Assert.False(rezultat.Tocno);
        Assert.Equal("Unesite odgovor (najviše 300 znakova).", rezultat.Greska);
    }

    [Fact]
    public void ProvjeraTeksta_PredugOdgovor_JeGreska()
    {
        var rezultat = new ProvjeraTeksta().Provjeri(new OdgovorZahtjev(1, new string('a', 301), null), Prihvaceni);

        Assert.NotNull(rezultat.Greska);
    }
}

public class OdabirPitanjaTests
{
    [Fact]
    public void NasumicanOdabir_NacinJeNasumicno()
    {
        Assert.Equal(NacinOdabira.Nasumicno, new NasumicanOdabir().Nacin);
    }

    [Fact]
    public async Task NasumicanOdabir_VracaSveFrazeSamoIzmijesane()
    {
        var fraze = Enumerable.Range(1, 6).Select(i => new Fraza { FrazaID = i }).ToList();

        var rezultat = (await new NasumicanOdabir().PoredajAsync(7, 1, fraze)).ToList();

        Assert.Equal(6, rezultat.Count);
        Assert.Equal(fraze.Select(f => f.FrazaID).OrderBy(x => x), rezultat.Select(f => f.FrazaID).OrderBy(x => x));
    }

    [Fact]
    public void OdabirPoGreskama_NacinJePoGreskama()
    {
        Assert.Equal(NacinOdabira.PoGreskama, new OdabirPoGreskama(Mock()).Nacin);
    }

    [Fact]
    public async Task OdabirPoGreskama_FraziseSNajvisePogresakaNaPrvom()
    {
        var podaci = Mock();
        var fraze = new List<Fraza>
        {
            new() { FrazaID = 1 }, new() { FrazaID = 2 }, new() { FrazaID = 3 }
        };
        podaci.GreskePoFraziAsync(7, 1).Returns(new Dictionary<int, int> { [3] = 4, [1] = 1 });

        var rezultat = (await new OdabirPoGreskama(podaci).PoredajAsync(7, 1, fraze)).Select(f => f.FrazaID).ToList();

        Assert.Equal(3, rezultat[0]);
        Assert.Equal(1, rezultat[1]);
        Assert.Equal(2, rezultat[2]);
    }

    private static IKvizPodaci Mock() => NSubstitute.Substitute.For<IKvizPodaci>();
}
