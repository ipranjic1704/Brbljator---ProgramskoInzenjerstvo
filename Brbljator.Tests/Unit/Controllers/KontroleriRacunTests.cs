using System.Security.Claims;
using Brbljator.Controllers;
using Brbljator.Models;
using Brbljator.Services.Fraze;
using Brbljator.Services.Kvizovi;
using Brbljator.Services.Prijava;
using Brbljator.Services.Statistike;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Brbljator.Tests.Unit.Controllers;

public class AdminControllerTests
{
    private readonly IAdminServis servis = Substitute.For<IAdminServis>();

    [Fact]
    public async Task Popis_VracaOk()
    {
        servis.SviAsync().Returns(new List<KorisnikPrikaz>());

        var r = await Kontroler.S(new AdminController(servis), 1, admin: true).Popis();

        Assert.IsType<OkObjectResult>(r);
    }

    [Fact]
    public async Task PostaviBlokiran_VlastitiRacun_BadRequest()
    {
        servis.PostaviBlokiranAsync(1, 1, true).Returns(RezultatBlokiranja.VlastitiRacun);

        var r = await Kontroler.S(new AdminController(servis), 1, admin: true).PostaviBlokiran(1, true);

        Assert.IsType<BadRequestObjectResult>(r);
    }

    [Fact]
    public async Task PostaviBlokiran_NepostojeciKorisnik_NotFound()
    {
        servis.PostaviBlokiranAsync(1, 9, true).Returns(RezultatBlokiranja.NePostoji);

        var r = await Kontroler.S(new AdminController(servis), 1, admin: true).PostaviBlokiran(9, true);

        Assert.IsType<NotFoundObjectResult>(r);
    }

    [Fact]
    public async Task PostaviBlokiran_Uspjeh_NoContent()
    {
        servis.PostaviBlokiranAsync(1, 9, false).Returns(RezultatBlokiranja.Uspjeh);

        var r = await Kontroler.S(new AdminController(servis), 1, admin: true).PostaviBlokiran(9, false);

        Assert.IsType<NoContentResult>(r);
    }
}

public class AuthControllerTests
{
    private readonly IPrijavaServis prijava = Substitute.For<IPrijavaServis>();
    private readonly IKolacicServis kolacic = Substitute.For<IKolacicServis>();
    private readonly IRacuni racuni = Substitute.For<IRacuni>();
    private readonly IHashLozinke hash = Substitute.For<IHashLozinke>();
    private AuthController Kontroler_() => Kontroler.S(new AuthController(prijava, kolacic, new Registracija(racuni, hash)));

    [Theory]
    [InlineData(null, "x")]
    [InlineData("  ", "x")]
    [InlineData("ana", "")]
    public async Task Login_NepotpunPodatak_BadRequest(string? ime, string? lozinka)
    {
        var r = await Kontroler_().Login(new LoginZahtjev(ime, lozinka));

        Assert.IsType<BadRequestObjectResult>(r);
        await prijava.DidNotReceive().PrijaviAsync(Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Login_PogresniPodaci_Unauthorized()
    {
        prijava.PrijaviAsync("ana", "kriva12").Returns(new RezultatPrijave(null, "Pogrešno"));

        var r = await Kontroler_().Login(new LoginZahtjev("ana", "kriva12"));

        Assert.IsType<UnauthorizedObjectResult>(r);
        await kolacic.DidNotReceive().IzdajAsync(Arg.Any<HttpContext>(), Arg.Any<Korisnik>());
    }

    [Fact]
    public async Task Login_Ispravno_IzdajeKolacicIVracaPodatke()
    {
        var korisnik = new Korisnik { IDUser = 2, KorisnickoIme = "ana", IsAdmin = false };
        prijava.PrijaviAsync("ana", "tajna123").Returns(new RezultatPrijave(korisnik, null));

        var r = await Kontroler_().Login(new LoginZahtjev("ana", "tajna123"));

        Assert.IsType<OkObjectResult>(r);
        await kolacic.Received(1).IzdajAsync(Arg.Any<HttpContext>(), korisnik);
    }

    [Fact]
    public async Task Registracija_NeispravnoJeBadRequest()
    {
        var r = await Kontroler_().Registracija(new RegistracijaZahtjev("a", "x", "y"));

        Assert.IsType<BadRequestObjectResult>(r);
        await kolacic.DidNotReceive().IzdajAsync(Arg.Any<HttpContext>(), Arg.Any<Korisnik>());
    }

    [Fact]
    public async Task Registracija_Ispravno_Created201()
    {
        hash.Hash(Arg.Any<string>()).Returns("h");
        racuni.ImeZauzetoAsync("ana", 0).Returns(false);
        racuni.EmailZauzetAsync("ana@mail.hr", 0).Returns(false);

        var r = await Kontroler_().Registracija(new RegistracijaZahtjev("ana", "ana@mail.hr", "tajna123"));

        Assert.Equal(201, Assert.IsAssignableFrom<ObjectResult>(r).StatusCode);
        await kolacic.Received(1).IzdajAsync(Arg.Any<HttpContext>(), Arg.Any<Korisnik>());
    }

    [Fact]
    public async Task Logout_PonistavaKolacicINoContent()
    {
        var r = await Kontroler_().Logout();

        Assert.IsType<NoContentResult>(r);
        await kolacic.Received(1).PonistiAsync(Arg.Any<HttpContext>());
    }

    [Fact]
    public void Ja_VracaImeIAdminZastavicu()
    {
        var r = Kontroler.S(new AuthController(prijava, kolacic, new Registracija(racuni, hash)), 3, admin: true).Ja();

        Assert.IsType<OkObjectResult>(r);
    }
}

public class ProfilControllerTests
{
    private readonly IRacuni racuni = Substitute.For<IRacuni>();
    private readonly IHashLozinke hash = Substitute.For<IHashLozinke>();
    private readonly IKolacicServis kolacic = Substitute.For<IKolacicServis>();

    private ProfilController Kontroler_() =>
        Kontroler.S(new ProfilController(racuni, new UredjivanjeProfila(racuni, hash), kolacic), 7);

    [Fact]
    public async Task Moj_NepostojeciKorisnik_NotFound()
    {
        racuni.NadjiAsync(7).Returns((Korisnik?)null);

        Assert.IsType<NotFoundObjectResult>(await Kontroler_().Moj());
    }

    [Fact]
    public async Task Moj_Postojeci_Ok()
    {
        racuni.NadjiAsync(7).Returns(new Korisnik { IDUser = 7, KorisnickoIme = "ana", Email = "a@b.hr" });

        Assert.IsType<OkObjectResult>(await Kontroler_().Moj());
    }

    [Fact]
    public async Task Uredi_Greska_BadRequest_BezNovogKolacica()
    {
        racuni.NadjiAsync(7).Returns((Korisnik?)null);

        var r = await Kontroler_().Uredi(new ProfilUnos("ana", "a@b.hr", "stara123", null));

        Assert.IsType<BadRequestObjectResult>(r);
        await kolacic.DidNotReceive().IzdajAsync(Arg.Any<Microsoft.AspNetCore.Http.HttpContext>(), Arg.Any<Korisnik>());
    }

    [Fact]
    public async Task Uredi_Uspjeh_NoContentIOsvjezavaKolacic()
    {
        var korisnik = new Korisnik { IDUser = 7, KorisnickoIme = "ana", Email = "a@b.hr", LozinkaHash = "h" };
        racuni.NadjiAsync(7).Returns(korisnik);
        hash.Odgovara("h", "stara123").Returns(true);
        racuni.ImeZauzetoAsync(Arg.Any<string>(), 7).Returns(false);
        racuni.EmailZauzetAsync(Arg.Any<string>(), 7).Returns(false);

        var r = await Kontroler_().Uredi(new ProfilUnos("ana2", "a2@b.hr", "stara123", null));

        Assert.IsType<NoContentResult>(r);
        await kolacic.Received(1).IzdajAsync(Arg.Any<Microsoft.AspNetCore.Http.HttpContext>(), korisnik);
    }
}
