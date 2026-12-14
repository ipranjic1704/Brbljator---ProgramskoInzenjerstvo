using Brbljator.Models;
using Brbljator.Services.Fraze;
using NSubstitute;

namespace Brbljator.Tests.Unit.Fraze;

// UNIT TEST: FrazaServis dobiva lažne (mock) repozitorije i validator.
// Baza i HTTP ne sudjeluju, pa test provjerava samo redoslijed koraka i pravila samog servisa.
public class FrazaServisTests
{
    private readonly IFrazaCitanje citanje = Substitute.For<IFrazaCitanje>();
    private readonly IFrazaPisanje pisanje = Substitute.For<IFrazaPisanje>();
    private readonly IValidatorFraze validator = Substitute.For<IValidatorFraze>();
    private readonly FrazaServis servis;

    public FrazaServisTests()
    {
        servis = new FrazaServis(citanje, pisanje, validator);
    }

    private static FrazaZahtjev Zahtjev(string? tekst = "  hello ", string? znacenje = " pozdrav ", string? situacija = "  kafić  ") =>
        new(tekst, znacenje, situacija, 1);

    [Fact]
    public async Task PopisAsync_BezFiltera_VracaSveFrazeKorisnika()
    {
        var fraze = new List<FrazaPrikaz> { new(1, "hello", "pozdrav", null, 1, "Engleski") };
        citanje.ZaKorisnikaAsync(7).Returns(fraze);

        var rezultat = await servis.PopisAsync(7, new UpitFraza(null, null, false));

        Assert.Same(fraze, rezultat);
    }

    [Fact]
    public async Task PopisAsync_SaSvimFilterima_PrimijeniloSeSvi()
    {
        citanje.ZaKorisnikaAsync(7).Returns(new List<FrazaPrikaz>
        {
            new(1, "Hello", "pozdrav", null, 1, "Engleski"),
            new(2, "bok", "hello", null, 1, "Engleski"),
            new(3, "Danke", "hvala", null, 2, "Njemački"),
            new(4, "Abend", "večer", null, 1, "Njemački")
        });

        // Jezik 1 -> ostaju 1, 2, 4; pretraga "hel" -> ostaju 1 (Tekst) i 2 (Znacenje);
        // sortiranje po jeziku, pa abecedno po tekstu: "bok" prije "Hello"
        var rezultat = await servis.PopisAsync(7, new UpitFraza(1, "  hel ", true));

        Assert.Equal(new[] { 2, 1 }, rezultat.Select(f => f.Id).ToArray());
    }

    [Fact]
    public async Task DodajAsync_GreskaValidatora_NePisePaVracaGresku()
    {
        validator.ProvjeriAsync(Arg.Any<Fraza>()).Returns(Task.FromResult<string?>("Odaberite jezik."));

        var rezultat = await servis.DodajAsync(7, Zahtjev());

        Assert.Null(rezultat.Id);
        Assert.Equal("Odaberite jezik.", rezultat.Greska);
        await pisanje.DidNotReceive().DodajAsync(Arg.Any<Fraza>());
    }

    [Fact]
    public async Task DodajAsync_Ispravno_ObrezujeUnosIPisePodKorisnikom()
    {
        validator.ProvjeriAsync(Arg.Any<Fraza>()).Returns(Task.FromResult<string?>(null));

        var rezultat = await servis.DodajAsync(7, Zahtjev());

        Assert.Null(rezultat.Greska);
        await pisanje.Received(1).DodajAsync(Arg.Is<Fraza>(f =>
            f.UserID == 7 && f.Tekst == "hello" && f.Znacenje == "pozdrav" && f.Situacija == "kafić"));
    }

    [Fact]
    public async Task DodajAsync_PraznaSituacija_SpremaSeKaoNull()
    {
        validator.ProvjeriAsync(Arg.Any<Fraza>()).Returns(Task.FromResult<string?>(null));

        await servis.DodajAsync(7, Zahtjev(situacija: "   "));

        await pisanje.Received(1).DodajAsync(Arg.Is<Fraza>(f => f.Situacija == null));
    }

    [Fact]
    public async Task DodajAsync_NullPolja_PretvaraSeUPrazanString()
    {
        validator.ProvjeriAsync(Arg.Any<Fraza>()).Returns(Task.FromResult<string?>(null));

        await servis.DodajAsync(7, Zahtjev(tekst: null, znacenje: null));

        await pisanje.Received(1).DodajAsync(Arg.Is<Fraza>(f => f.Tekst == "" && f.Znacenje == ""));
    }

    [Fact]
    public async Task UrediAsync_FrazaNePostoji_VracaNePostoji()
    {
        pisanje.ZaIzmjenuAsync(7, 99).Returns((Fraza?)null);

        var rezultat = await servis.UrediAsync(7, 99, Zahtjev());

        Assert.Equal(StatusIzmjene.NePostoji, rezultat.Status);
        await pisanje.DidNotReceive().SpremiAsync();
    }

    [Fact]
    public async Task UrediAsync_NeispravanUnos_NePromijeniFrazuINeSprema()
    {
        var fraza = new Fraza { FrazaID = 5, UserID = 7, Tekst = "stari", Znacenje = "old" };
        pisanje.ZaIzmjenuAsync(7, 5).Returns(fraza);
        validator.ProvjeriAsync(Arg.Any<Fraza>()).Returns(Task.FromResult<string?>("Predugačak tekst."));

        var rezultat = await servis.UrediAsync(7, 5, Zahtjev());

        Assert.Equal(StatusIzmjene.Neispravno, rezultat.Status);
        Assert.Equal("Predugačak tekst.", rezultat.Greska);
        // Praćena fraza ostaje netaknuta jer se provjerava kopija
        Assert.Equal("stari", fraza.Tekst);
        await pisanje.DidNotReceive().SpremiAsync();
    }

    [Fact]
    public async Task UrediAsync_Ispravno_PrimjenjujeIzmjenuINaprema()
    {
        var fraza = new Fraza { FrazaID = 5, UserID = 7, Tekst = "stari", Znacenje = "old" };
        pisanje.ZaIzmjenuAsync(7, 5).Returns(fraza);
        validator.ProvjeriAsync(Arg.Any<Fraza>()).Returns(Task.FromResult<string?>(null));

        var rezultat = await servis.UrediAsync(7, 5, Zahtjev());

        Assert.Equal(StatusIzmjene.Uspjeh, rezultat.Status);
        Assert.Equal("hello", fraza.Tekst);
        Assert.Equal("pozdrav", fraza.Znacenje);
        Assert.Equal("kafić", fraza.Situacija);
        await pisanje.Received(1).SpremiAsync();
    }

    [Fact]
    public async Task ObrisiAsync_FrazaNePostoji_VracaFalse()
    {
        pisanje.ZaIzmjenuAsync(7, 1).Returns((Fraza?)null);

        Assert.False(await servis.ObrisiAsync(7, 1));
        await pisanje.DidNotReceive().SpremiAsync();
    }

    [Fact]
    public async Task ObrisiAsync_PostojecaFraza_OznacujeObrisanomINaprema()
    {
        var fraza = new Fraza { FrazaID = 1, UserID = 7 };
        pisanje.ZaIzmjenuAsync(7, 1).Returns(fraza);

        Assert.True(await servis.ObrisiAsync(7, 1));
        Assert.True(fraza.Obrisana);
        await pisanje.Received(1).SpremiAsync();
    }
}
