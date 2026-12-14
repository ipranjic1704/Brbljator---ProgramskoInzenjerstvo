using Brbljator.Models;
using Brbljator.Services.Prijava;
using NSubstitute;

namespace Brbljator.Tests.Unit.Prijava;

// UNIT TESTOVI za KorisnikBuilder, PravilaRacuna, IzmjenaRacuna (Registracija, UredjivanjeProfila).
// Hash i repozitorij su lažni objekti; Hash se zamjenjuje jednostavnim pravilom "hash:<lozinka>".
public class KorisnikBuilderTests
{
    private readonly IHashLozinke hash = Substitute.For<IHashLozinke>();

    public KorisnikBuilderTests()
    {
        hash.Hash(Arg.Any<string>()).Returns(ci => "hash:" + ci.Arg<string>());
    }

    [Fact]
    public void Build_ValidniPodaci_NormaliziraIHashiraLozinku()
    {
        var korisnik = new KorisnikBuilder(hash)
            .KorisnickoIme("  Ana  ")
            .Email("  ANA@Mail.HR ")
            .Lozinka("tajna123")
            .Build();

        Assert.Equal("Ana", korisnik.KorisnickoIme);
        Assert.Equal("ana@mail.hr", korisnik.Email);
        Assert.Equal("hash:tajna123", korisnik.LozinkaHash);
        Assert.False(korisnik.IsAdmin);
    }

    [Fact]
    public void KaoAdmin_PostavljaAdminZastavicu()
    {
        var korisnik = new KorisnikBuilder(hash)
            .KorisnickoIme("admin").Email("a@b.hr").Lozinka("admin123").KaoAdmin().Build();

        Assert.True(korisnik.IsAdmin);
    }

    [Fact]
    public void Build_BezLozinke_BacaIznimku()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            new KorisnikBuilder(hash).KorisnickoIme("ana").Email("ana@mail.hr").Build());

        Assert.Equal("Lozinka nije postavljena.", ex.Message);
    }

    [Fact]
    public void Build_NeispravnoIme_BacaIznimkuIHashNikadNePozove()
    {
        Assert.Throws<InvalidOperationException>(() =>
            new KorisnikBuilder(hash).KorisnickoIme("a!").Email("ana@mail.hr").Lozinka("tajna123").Build());

        hash.DidNotReceive().Hash(Arg.Any<string>());
    }

    [Fact]
    public void Build_NeispravanEmail_BacaIznimku()
    {
        Assert.Throws<InvalidOperationException>(() =>
            new KorisnikBuilder(hash).KorisnickoIme("ana").Email("nije-email").Lozinka("tajna123").Build());
    }
}

public class PravilaRacunaTests
{
    [Theory]
    [InlineData("ana", null)]
    [InlineData("ana.k_1-2", null)]
    [InlineData("an", "Korisničko ime mora imati 3–50 znakova: slova bez dijakritika, brojke, točka, crtica ili podvlaka.")]
    [InlineData("čaja", "Korisničko ime mora imati 3–50 znakova: slova bez dijakritika, brojke, točka, crtica ili podvlaka.")]
    [InlineData("ana k", "Korisničko ime mora imati 3–50 znakova: slova bez dijakritika, brojke, točka, crtica ili podvlaka.")]
    public void ProvjeriIme_RazlicitiUnosi(string ime, string? ocekivano) =>
        Assert.Equal(ocekivano, PravilaRacuna.ProvjeriIme(ime));

    [Fact]
    public void ProvjeriIme_PredugoIme_JeGreska()
    {
        Assert.NotNull(PravilaRacuna.ProvjeriIme(new string('a', 51)));
    }

    [Theory]
    [InlineData("a@b.hr", null)]
    [InlineData("bez-znaka-at.hr", "Unesite ispravnu e-mail adresu.")]
    [InlineData("a@b", "Unesite ispravnu e-mail adresu.")]
    public void ProvjeriEmail_RazlicitiUnosi(string email, string? ocekivano) =>
        Assert.Equal(ocekivano, PravilaRacuna.ProvjeriEmail(email));

    [Fact]
    public void ProvjeriEmail_PredugacakJeGreska()
    {
        var email = new string('a', 95) + "@b.hr";   // 100 znakova je dopušteno, 101 nije
        Assert.Null(PravilaRacuna.ProvjeriEmail(email));
        Assert.NotNull(PravilaRacuna.ProvjeriEmail(email + "x"));
    }

    [Theory]
    [InlineData("tajna1", null)]
    [InlineData("abc12", "Lozinka mora imati 6–100 znakova.")]
    [InlineData("abcdef", "Lozinka mora sadržavati barem jedno slovo i jednu brojku.")]
    [InlineData("123456", "Lozinka mora sadržavati barem jedno slovo i jednu brojku.")]
    public void ProvjeriLozinku_RazlicitiUnosi(string lozinka, string? ocekivano) =>
        Assert.Equal(ocekivano, PravilaRacuna.ProvjeriLozinku(lozinka));

    [Fact]
    public void ProvjeriLozinku_PredugaJeGreska()
    {
        Assert.NotNull(PravilaRacuna.ProvjeriLozinku(new string('a', 99) + "1" + "x"));
    }

    [Fact]
    public void Normalizacija_ObrezujeIImeIPretvaraEmailUMala()
    {
        Assert.Equal("ana", PravilaRacuna.NormalizirajIme("  ana "));
        Assert.Equal("ana@b.hr", PravilaRacuna.NormalizirajEmail(" ANA@B.hr "));
    }
}

public class RegistracijaTests
{
    private readonly IRacuni racuni = Substitute.For<IRacuni>();
    private readonly IHashLozinke hash = Substitute.For<IHashLozinke>();
    private readonly Registracija registracija;

    public RegistracijaTests()
    {
        hash.Hash(Arg.Any<string>()).Returns(ci => "hash:" + ci.Arg<string>());
        racuni.ImeZauzetoAsync(Arg.Any<string>(), 0).Returns(false);
        racuni.EmailZauzetAsync(Arg.Any<string>(), 0).Returns(false);
        registracija = new Registracija(racuni, hash);
    }

    private static RegistracijaZahtjev Zahtjev(string ime = "ana", string email = "ana@mail.hr", string lozinka = "tajna123") =>
        new(ime, email, lozinka);

    [Fact]
    public async Task IzvrsiAsync_NeispravanUnos_VracaGreskuBezSpremanja()
    {
        var rezultat = await registracija.IzvrsiAsync(Zahtjev(lozinka: "kratko"));

        Assert.Null(rezultat.Korisnik);
        Assert.NotNull(rezultat.Greska);
        await racuni.DidNotReceive().SpremiAsync(Arg.Any<Korisnik>());
    }

    [Fact]
    public async Task IzvrsiAsync_ZauzetoIme_VracaGresku()
    {
        racuni.ImeZauzetoAsync("ana", 0).Returns(true);

        var rezultat = await registracija.IzvrsiAsync(Zahtjev());

        Assert.Equal("Korisničko ime je zauzeto.", rezultat.Greska);
        await racuni.DidNotReceive().SpremiAsync(Arg.Any<Korisnik>());
    }

    [Fact]
    public async Task IzvrsiAsync_ZauzetEmail_VracaGresku()
    {
        racuni.EmailZauzetAsync("ana@mail.hr", 0).Returns(true);

        var rezultat = await registracija.IzvrsiAsync(Zahtjev());

        Assert.Equal("Račun s ovom e-mail adresom već postoji.", rezultat.Greska);
    }

    [Fact]
    public async Task IzvrsiAsync_Ispravno_SpremaKorisnikaSHashomLozinke()
    {
        var rezultat = await registracija.IzvrsiAsync(Zahtjev());

        Assert.NotNull(rezultat.Korisnik);
        Assert.Equal("hash:tajna123", rezultat.Korisnik!.LozinkaHash);
        await racuni.Received(1).SpremiAsync(Arg.Is<Korisnik>(k => k.KorisnickoIme == "ana" && k.Email == "ana@mail.hr"));
    }
}

public class UredjivanjeProfilaTests
{
    private readonly IRacuni racuni = Substitute.For<IRacuni>();
    private readonly IHashLozinke hash = Substitute.For<IHashLozinke>();
    private readonly UredjivanjeProfila uredjivanje;
    private readonly Korisnik postojeci = new() { IDUser = 7, KorisnickoIme = "ana", Email = "ana@mail.hr", LozinkaHash = "stari-hash" };

    public UredjivanjeProfilaTests()
    {
        hash.Hash(Arg.Any<string>()).Returns(ci => "hash:" + ci.Arg<string>());
        // Opći slučaj mora biti postavljen PRIJE specifičnog: NSubstitute uzima posljednje podudaranje
        hash.Odgovara("stari-hash", Arg.Any<string>()).Returns(false);
        hash.Odgovara("stari-hash", "stara123").Returns(true);
        racuni.NadjiAsync(7).Returns(postojeci);
        racuni.ImeZauzetoAsync(Arg.Any<string>(), 7).Returns(false);
        racuni.EmailZauzetAsync(Arg.Any<string>(), 7).Returns(false);
        uredjivanje = new UredjivanjeProfila(racuni, hash);
    }

    private static ProfilZahtjev Zahtjev(string? trenutna = "stara123", string? nova = null, string ime = "ana2", string email = "ana2@mail.hr") =>
        new(7, new ProfilUnos(ime, email, trenutna, nova));

    [Fact]
    public async Task IzvrsiAsync_BezTrenutneLozinke_VracaGresku()
    {
        var rezultat = await uredjivanje.IzvrsiAsync(Zahtjev(trenutna: ""));

        Assert.Equal("Unesite trenutnu lozinku.", rezultat.Greska);
        await racuni.DidNotReceive().SpremiAsync(Arg.Any<Korisnik>());
    }

    [Fact]
    public async Task IzvrsiAsync_KrivaTrenutnaLozinka_NeSpremaNiIzmjenu()
    {
        var rezultat = await uredjivanje.IzvrsiAsync(Zahtjev(trenutna: "kriva1"));

        Assert.Equal("Trenutna lozinka nije točna.", rezultat.Greska);
        Assert.Equal("ana", postojeci.KorisnickoIme);   // izvorni korisnik nije promijenjen
        await racuni.DidNotReceive().SpremiAsync(Arg.Any<Korisnik>());
    }

    [Fact]
    public async Task IzvrsiAsync_NepostojeciKorisnik_VracaGresku()
    {
        racuni.NadjiAsync(7).Returns((Korisnik?)null);

        var rezultat = await uredjivanje.IzvrsiAsync(Zahtjev());

        Assert.Equal("Korisnik ne postoji.", rezultat.Greska);
    }

    [Fact]
    public async Task IzvrsiAsync_ZauzetoImeNakonIzmjene_VracaGreskuIzmjenaSeNeSprema()
    {
        racuni.ImeZauzetoAsync("ana2", 7).Returns(true);

        var rezultat = await uredjivanje.IzvrsiAsync(Zahtjev());

        Assert.Equal("Korisničko ime je zauzeto.", rezultat.Greska);
        await racuni.DidNotReceive().SpremiAsync(Arg.Any<Korisnik>());
    }

    [Fact]
    public async Task IzvrsiAsync_BezNoveLozinke_MijenjaImeIEmailAliNeLozinku()
    {
        var rezultat = await uredjivanje.IzvrsiAsync(Zahtjev(nova: null));

        Assert.Null(rezultat.Greska);
        Assert.Equal("ana2", rezultat.Korisnik!.KorisnickoIme);
        Assert.Equal("ana2@mail.hr", rezultat.Korisnik.Email);
        Assert.Equal("stari-hash", rezultat.Korisnik.LozinkaHash);
        await racuni.Received(1).SpremiAsync(postojeci);
    }

    [Fact]
    public async Task IzvrsiAsync_SNovomLozinkom_HashiraNovuLozinku()
    {
        var rezultat = await uredjivanje.IzvrsiAsync(Zahtjev(nova: "nova1234"));

        Assert.Equal("hash:nova1234", rezultat.Korisnik!.LozinkaHash);
    }

    [Fact]
    public async Task IzvrsiAsync_SlabaNovaLozinka_VracaGresku()
    {
        var rezultat = await uredjivanje.IzvrsiAsync(Zahtjev(nova: "samoslova"));

        Assert.NotNull(rezultat.Greska);
        await racuni.DidNotReceive().SpremiAsync(Arg.Any<Korisnik>());
    }
}
