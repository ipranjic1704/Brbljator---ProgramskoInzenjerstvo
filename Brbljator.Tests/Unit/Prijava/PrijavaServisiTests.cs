using System.Security.Claims;
using Brbljator.Models;
using Brbljator.Services.Prijava;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace Brbljator.Tests.Unit.Prijava;

// UNIT TESTOVI: PrijavaServis, provjere prijave, AdminServis, KolacicServis i PasswordHasherAdapter.
public class PrijavaServisTests
{
    private readonly ICitanjeZaPrijavu korisnici = Substitute.For<ICitanjeZaPrijavu>();
    private readonly IHashLozinke hash = Substitute.For<IHashLozinke>();

    private static Korisnik Ana(bool blokiran = false) =>
        new() { IDUser = 3, KorisnickoIme = "ana", Email = "ana@mail.hr", LozinkaHash = "h", Blokiran = blokiran };

    private PrijavaServis Servis() =>
        new(korisnici, [new ProvjeraIspravneLozinke(hash), new ProvjeraBlokiranogRacuna()]);

    [Fact]
    public async Task PrijaviAsync_NepostojeciKorisnik_VracaIstuPorukuKaoZaLozinku()
    {
        korisnici.NadjiAsync("nitko").Returns((Korisnik?)null);

        var rezultat = await Servis().PrijaviAsync("nitko", "bilo1234");

        Assert.Null(rezultat.Korisnik);
        Assert.Equal(ProvjeraPrijave.PorukaPogresnaPrijava, rezultat.Poruka);
    }

    [Fact]
    public async Task PrijaviAsync_ImeSeObrezuje()
    {
        korisnici.NadjiAsync("ana").Returns(Ana());
        hash.Odgovara("h", "pass12").Returns(true);

        var rezultat = await Servis().PrijaviAsync("  ana  ", "pass12");

        Assert.NotNull(rezultat.Korisnik);
        await korisnici.Received(1).NadjiAsync("ana");
    }

    [Fact]
    public async Task PrijaviAsync_KrivaLozinka_VracaPoruku()
    {
        korisnici.NadjiAsync("ana").Returns(Ana());
        hash.Odgovara("h", "kriva12").Returns(false);

        var rezultat = await Servis().PrijaviAsync("ana", "kriva12");

        Assert.Null(rezultat.Korisnik);
        Assert.Equal(ProvjeraPrijave.PorukaPogresnaPrijava, rezultat.Poruka);
    }

    [Fact]
    public async Task PrijaviAsync_BlokiranRacunSTocnomLozinkom_VracaPorukuOBlokadi()
    {
        korisnici.NadjiAsync("ana").Returns(Ana(blokiran: true));
        hash.Odgovara("h", "pass12").Returns(true);

        var rezultat = await Servis().PrijaviAsync("ana", "pass12");

        Assert.Equal("Vaš račun je blokiran. Obratite se administratoru.", rezultat.Poruka);
    }

    [Fact]
    public async Task PrijaviAsync_BlokiranRacunSKrivomLozinkom_NeOtkrivaBlokadu()
    {
        korisnici.NadjiAsync("ana").Returns(Ana(blokiran: true));
        hash.Odgovara("h", "kriva12").Returns(false);

        var rezultat = await Servis().PrijaviAsync("ana", "kriva12");

        Assert.Equal(ProvjeraPrijave.PorukaPogresnaPrijava, rezultat.Poruka);
    }

    [Fact]
    public void ProvjeraIspravneLozinke_OdgovaraVracaNullInacePoruku()
    {
        hash.Odgovara("h", "dobra").Returns(true);
        var provjera = new ProvjeraIspravneLozinke(hash);

        Assert.Null(provjera.Provjeri(Ana(), "dobra"));
        Assert.Equal(ProvjeraPrijave.PorukaPogresnaPrijava, provjera.Provjeri(Ana(), "losa"));
    }

    [Fact]
    public void ProvjeraBlokiranogRacuna_BlokiranJeGreska()
    {
        var provjera = new ProvjeraBlokiranogRacuna();

        Assert.Null(provjera.Provjeri(Ana(blokiran: false), "x"));
        Assert.NotNull(provjera.Provjeri(Ana(blokiran: true), "x"));
    }

    [Fact]
    public async Task AdminServis_SviAsync_DelegiraRepozitoriju()
    {
        var admin = Substitute.For<IAdministracijaKorisnika>();
        var popis = new List<KorisnikPrikaz> { new(1, "ana", "a@b.hr", false, false) };
        admin.SviAsync().Returns(popis);

        Assert.Same(popis, await new AdminServis(admin).SviAsync());
    }

    [Fact]
    public async Task AdminServis_NeMozeBlokiratiVlastitiRacun()
    {
        var admin = Substitute.For<IAdministracijaKorisnika>();

        var rezultat = await new AdminServis(admin).PostaviBlokiranAsync(5, 5, true);

        Assert.Equal(RezultatBlokiranja.VlastitiRacun, rezultat);
        await admin.DidNotReceive().PostaviBlokiranAsync(Arg.Any<int>(), Arg.Any<bool>());
    }

    [Theory]
    [InlineData(true, RezultatBlokiranja.Uspjeh)]
    [InlineData(false, RezultatBlokiranja.NePostoji)]
    public async Task AdminServis_TuđiRacun_RezultatOvisiOTomeJeLiPostojao(bool uspjeh, RezultatBlokiranja ocekivano)
    {
        var admin = Substitute.For<IAdministracijaKorisnika>();
        admin.PostaviBlokiranAsync(9, true).Returns(uspjeh);

        Assert.Equal(ocekivano, await new AdminServis(admin).PostaviBlokiranAsync(5, 9, true));
    }

    [Fact]
    public void PasswordHasherAdapter_HashIVerifikacija()
    {
        var adapter = new PasswordHasherAdapter();

        var hash = adapter.Hash("tajna123");

        Assert.NotEqual("tajna123", hash);
        Assert.True(adapter.Odgovara(hash, "tajna123"));
        Assert.False(adapter.Odgovara(hash, "kriva123"));
    }

    [Fact]
    public void PasswordHasherAdapter_IstaLozinkaDajeRazliciteHashove()
    {
        var adapter = new PasswordHasherAdapter();

        Assert.NotEqual(adapter.Hash("tajna123"), adapter.Hash("tajna123"));   // sol je različit
    }

    [Fact]
    public async Task KolacicServis_IzdajAsync_UpisujeIdImeIUlogu()
    {
        var auth = Substitute.For<IAuthenticationService>();
        var sp = new ServiceCollection().AddSingleton(auth).BuildServiceProvider();
        var kontekst = new DefaultHttpContext { RequestServices = sp };

        await new KolacicServis().IzdajAsync(kontekst, new Korisnik { IDUser = 3, KorisnickoIme = "admin", IsAdmin = true });

        await auth.Received(1).SignInAsync(kontekst, CookieAuthenticationDefaults.AuthenticationScheme,
            Arg.Is<ClaimsPrincipal>(p =>
                p.FindFirst(ClaimTypes.NameIdentifier)!.Value == "3" &&
                p.FindFirst(ClaimTypes.Name)!.Value == "admin" &&
                p.IsInRole("Admin")),
            Arg.Any<AuthenticationProperties?>());
    }

    [Fact]
    public async Task KolacicServis_KorisnikBezAdminaNemaUlogu()
    {
        var auth = Substitute.For<IAuthenticationService>();
        var sp = new ServiceCollection().AddSingleton(auth).BuildServiceProvider();
        var kontekst = new DefaultHttpContext { RequestServices = sp };

        await new KolacicServis().IzdajAsync(kontekst, new Korisnik { IDUser = 4, KorisnickoIme = "test" });

        await auth.Received(1).SignInAsync(kontekst, CookieAuthenticationDefaults.AuthenticationScheme,
            Arg.Is<ClaimsPrincipal>(p => !p.IsInRole("Admin")),
            Arg.Any<AuthenticationProperties?>());
    }

    [Fact]
    public async Task KolacicServis_PonistiAsync_OdjavljujeShemu()
    {
        var auth = Substitute.For<IAuthenticationService>();
        var sp = new ServiceCollection().AddSingleton(auth).BuildServiceProvider();
        var kontekst = new DefaultHttpContext { RequestServices = sp };

        await new KolacicServis().PonistiAsync(kontekst);

        await auth.Received(1).SignOutAsync(kontekst, CookieAuthenticationDefaults.AuthenticationScheme, Arg.Any<AuthenticationProperties?>());
    }
}
