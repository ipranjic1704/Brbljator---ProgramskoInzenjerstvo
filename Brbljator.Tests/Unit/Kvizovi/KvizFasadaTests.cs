using Brbljator.Models;
using Brbljator.Services.Kvizovi;
using Microsoft.EntityFrameworkCore.Storage;
using NSubstitute;

namespace Brbljator.Tests.Unit.Kvizovi;

// UNIT TESTOVI FASADE: KvizFasada se pokreće sa stvarnim strategijama, sastavljačima, provjerama
// i pretplatnicima, a jedino je baza zamijenjena lažnim objektom (IKvizPodaci).
public class KvizFasadaTests
{
    private readonly IKvizPodaci podaci = Substitute.For<IKvizPodaci>();
    private readonly IReakcijaNaZavrsenKviz reakcija = Substitute.For<IReakcijaNaZavrsenKviz>();
    private readonly KvizFasada fasada;

    public KvizFasadaTests()
    {
        reakcija.ObradiAsync(Arg.Any<Kviz>()).Returns(Task.CompletedTask);
        podaci.ZapocniTransakcijuAsync().Returns(Task.FromResult(Substitute.For<IDbContextTransaction>()));

        fasada = new KvizFasada(
            podaci,
            [new NasumicanOdabir(), new OdabirPoGreskama(podaci)],
            [new FlipCardSastavljac(), new AbcdSastavljac(), new UpisivanjeSastavljac(), new PovezivanjeSastavljac()],
            [new ProvjeraSamoprocjene(), new ProvjeraTeksta()],
            [reakcija]);
    }

    private static Fraza F(int id, string tekst, string znacenje) =>
        new() { FrazaID = id, UserID = 7, JezikID = 1, Tekst = tekst, Znacenje = znacenje };

    private static Kviz K(TipKviza tip, params KvizFraza[] pitanja) =>
        new() { KvizID = 1, UserID = 7, JezikID = 1, Tip = tip, Pitanja = pitanja.ToList() };

    private static KvizFraza P(Fraza f, int redni, bool? tocno = null) =>
        new() { KvizID = 1, FrazaID = f.FrazaID, Fraza = f, RedniBroj = redni, Tocno = tocno };

    // ----- NoviAsync -----

    [Fact]
    public async Task NoviAsync_BezTipa_VracaGresku()
    {
        var rezultat = await fasada.NoviAsync(7, new NoviKvizZahtjev(null, 1, null, null));

        Assert.Null(rezultat.Kviz);
        Assert.Equal("Odaberite tip kviza.", rezultat.Greska);
    }

    [Fact]
    public async Task NoviAsync_NepoznatTip_VracaGresku()
    {
        var rezultat = await fasada.NoviAsync(7, new NoviKvizZahtjev((TipKviza)99, 1, null, null));

        Assert.Equal("Odaberite tip kviza.", rezultat.Greska);
    }

    [Fact]
    public async Task NoviAsync_NepoznatNacinOdabira_VracaGresku()
    {
        var rezultat = await fasada.NoviAsync(7, new NoviKvizZahtjev(TipKviza.FlipCard, 1, null, (NacinOdabira)42));

        Assert.Equal("Odaberite način odabira pitanja.", rezultat.Greska);
    }

    [Fact]
    public async Task NoviAsync_NemaFraza_VracaGreskuSastavljaca()
    {
        podaci.FrazeAsync(7, 1).Returns(new List<Fraza>());

        var rezultat = await fasada.NoviAsync(7, new NoviKvizZahtjev(TipKviza.FlipCard, 1, null, null));

        Assert.Equal("Nemate nijednu frazu za odabrani jezik.", rezultat.Greska);
        await podaci.DidNotReceive().DodajAsync(Arg.Any<Kviz>());
    }

    [Fact]
    public async Task NoviAsync_Ispravno_SpremaKvizSaTraženimBrojemPitanja()
    {
        podaci.FrazeAsync(7, 1).Returns(new List<Fraza>
        {
            F(1, "dog", "pas"), F(2, "cat", "mačka"), F(3, "bird", "ptica")
        });

        var rezultat = await fasada.NoviAsync(7, new NoviKvizZahtjev(TipKviza.FlipCard, 1, 2, NacinOdabira.Nasumicno));

        Assert.Null(rezultat.Greska);
        Assert.NotNull(rezultat.Kviz);
        Assert.Equal(2, rezultat.Kviz!.Pitanja.Count);
        Assert.All(rezultat.Kviz.Pitanja, p => Assert.Null(p.Opcije));
        await podaci.Received(1).DodajAsync(Arg.Is<Kviz>(k =>
            k.UserID == 7 && k.JezikID == 1 && k.Tip == TipKviza.FlipCard &&
            k.Pitanja.Count == 2 && k.Pitanja[0].RedniBroj == 1 && k.Pitanja[1].RedniBroj == 2));
    }

    [Fact]
    public async Task NoviAsync_PoGreskama_KoristiOdabirPoGreskama()
    {
        var a = F(1, "dog", "pas");
        var b = F(2, "cat", "mačka");
        podaci.FrazeAsync(7, 1).Returns(new List<Fraza> { a, b });
        podaci.GreskePoFraziAsync(7, 1).Returns(new Dictionary<int, int> { [2] = 5 });

        var rezultat = await fasada.NoviAsync(7, new NoviKvizZahtjev(TipKviza.FlipCard, 1, 1, NacinOdabira.PoGreskama));

        // Fraza s najviše grešaka (cat) mora biti prva
        Assert.Equal(2, rezultat.Kviz!.Pitanja[0].FrazaId);
        await podaci.Received(1).GreskePoFraziAsync(7, 1);
    }

    [Fact]
    public async Task NoviAsync_Abcd_VracaOpcijeUzPitanja()
    {
        podaci.FrazeAsync(7, 1).Returns(new List<Fraza>
        {
            F(1, "dog", "pas"), F(2, "cat", "mačka"), F(3, "bird", "ptica"), F(4, "fish", "riba"), F(5, "pig", "svinja")
        });

        var rezultat = await fasada.NoviAsync(7, new NoviKvizZahtjev(TipKviza.Abcd, 1, 1, null));

        var pitanje = rezultat.Kviz!.Pitanja.Single();
        Assert.Equal(4, pitanje.Opcije!.Length);
        Assert.Contains(pitanje.Opcije, o => o == "pas" || o == "mačka" || o == "ptica" || o == "riba" || o == "svinja");
    }

    [Fact]
    public async Task NoviAsync_Povezivanje_VracaPonudeniPrijevode()
    {
        podaci.FrazeAsync(7, 1).Returns(new List<Fraza> { F(1, "dog", "pas"), F(2, "cat", "mačka") });

        var rezultat = await fasada.NoviAsync(7, new NoviKvizZahtjev(TipKviza.Povezivanje, 1, null, null));

        Assert.NotNull(rezultat.Kviz!.Ponudjeni);
        Assert.Equal(2, rezultat.Kviz.Ponudjeni!.Length);
    }

    // ----- OdgovoriAsync -----

    [Fact]
    public async Task OdgovoriAsync_KvizIliPitanjeNePostoje_VracaNePostoji()
    {
        podaci.SPitanjimaAsync(1, 7).Returns((Kviz?)null);

        var rezultat = await fasada.OdgovoriAsync(7, 1, new OdgovorZahtjev(1, "x", null));

        Assert.Equal(StatusOdgovora.NePostoji, rezultat.Status);
    }

    [Fact]
    public async Task OdgovoriAsync_VecOdgovoreno_VracaStatus()
    {
        var f = F(1, "dog", "pas");
        podaci.SPitanjimaAsync(1, 7).Returns(K(TipKviza.Upisivanje, P(f, 1, tocno: true)));

        var rezultat = await fasada.OdgovoriAsync(7, 1, new OdgovorZahtjev(1, "pas", null));

        Assert.Equal(StatusOdgovora.VecOdgovoreno, rezultat.Status);
    }

    [Fact]
    public async Task OdgovoriAsync_NeispravanUnos_VracaGreskuProvjere()
    {
        var f = F(1, "dog", "pas");
        podaci.SPitanjimaAsync(1, 7).Returns(K(TipKviza.FlipCard, P(f, 1)));
        podaci.FrazeAsync(7, 1).Returns(new List<Fraza> { f });

        var rezultat = await fasada.OdgovoriAsync(7, 1, new OdgovorZahtjev(1, null, null));

        Assert.Equal(StatusOdgovora.Neispravno, rezultat.Status);
        Assert.Equal("Označite znate li frazu.", rezultat.Greska);
        await podaci.DidNotReceive().SpremiAsync();
    }

    [Fact]
    public async Task OdgovoriAsync_TockanOdgovorNaZadnjePitanje_ZavrsavaKvizIObavjestava()
    {
        var f = F(1, "dog", "pas");
        var kviz = K(TipKviza.Upisivanje, P(f, 1));
        podaci.SPitanjimaAsync(1, 7).Returns(kviz);
        podaci.FrazeAsync(7, 1).Returns(new List<Fraza> { f });

        var rezultat = await fasada.OdgovoriAsync(7, 1, new OdgovorZahtjev(1, "  PAS. ", null));

        Assert.Equal(StatusOdgovora.Uspjeh, rezultat.Status);
        Assert.True(rezultat.Tocno == true);
        Assert.True(rezultat.Zavrsen);
        Assert.Equal("pas", rezultat.TocanOdgovor);
        Assert.NotNull(kviz.DatumZavrsetka);
        await podaci.Received(1).SpremiAsync();
        await reakcija.Received(1).ObradiAsync(kviz);
    }

    [Fact]
    public async Task OdgovoriAsync_PrihvacaSveDopustenePrijevode()
    {
        var pas = F(1, "dog", "pas");
        var drugi = F(2, "dog", "pseto");   // drugi prijevod iste fraze, isti korisnik
        var kviz = K(TipKviza.Upisivanje, P(pas, 1));
        podaci.SPitanjimaAsync(1, 7).Returns(kviz);
        podaci.FrazeAsync(7, 1).Returns(new List<Fraza> { pas, drugi });

        var rezultat = await fasada.OdgovoriAsync(7, 1, new OdgovorZahtjev(1, "pseto", null));

        Assert.True(rezultat.Tocno == true);
    }

    [Fact]
    public async Task OdgovoriAsync_NijeZadnjePitanje_NeObavjestavaPretplatnike()
    {
        var a = F(1, "dog", "pas");
        var b = F(2, "cat", "mačka");
        var kviz = K(TipKviza.Upisivanje, P(a, 1), P(b, 2));
        podaci.SPitanjimaAsync(1, 7).Returns(kviz);
        podaci.FrazeAsync(7, 1).Returns(new List<Fraza> { a, b });

        var rezultat = await fasada.OdgovoriAsync(7, 1, new OdgovorZahtjev(1, "pas", null));

        Assert.False(rezultat.Zavrsen);
        Assert.Null(kviz.DatumZavrsetka);
        await reakcija.DidNotReceive().ObradiAsync(Arg.Any<Kviz>());
    }

    // ----- RezultatAsync -----

    [Fact]
    public async Task RezultatAsync_KvizNePostoji_VracaNull()
    {
        podaci.SPitanjimaAsync(1, 7).Returns((Kviz?)null);

        Assert.Null(await fasada.RezultatAsync(7, 1));
    }

    [Fact]
    public async Task RezultatAsync_RacunaPostotakIRedoslijed()
    {
        var a = F(1, "dog", "pas");
        var b = F(2, "cat", "mačka");
        var c = F(3, "bird", "ptica");
        // Redni broj 2 dolazi prije 1 u listi, pa se mora vratiti sortirano
        var kviz = K(TipKviza.Abcd, P(b, 2, tocno: false), P(a, 1, tocno: true), P(c, 3, tocno: true));
        kviz.DatumZavrsetka = DateTime.UtcNow;
        podaci.SPitanjimaAsync(1, 7).Returns(kviz);

        var rezultat = await fasada.RezultatAsync(7, 1);

        Assert.NotNull(rezultat);
        Assert.True(rezultat!.Zavrsen);
        Assert.Equal(3, rezultat.BrojPitanja);
        Assert.Equal(2, rezultat.BrojTocnih);
        Assert.Equal(67, rezultat.Postotak);
        Assert.Equal(new[] { "dog", "cat", "bird" }, rezultat.Pitanja.Select(p => p.Tekst).ToArray());
    }

    [Fact]
    public async Task RezultatAsync_BezPitanja_PostotakJeNula()
    {
        podaci.SPitanjimaAsync(1, 7).Returns(K(TipKviza.Abcd));

        var rezultat = await fasada.RezultatAsync(7, 1);

        Assert.False(rezultat!.Zavrsen);
        Assert.Equal(0, rezultat.Postotak);
    }
}
