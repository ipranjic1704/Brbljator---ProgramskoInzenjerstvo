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

// UNIT TESTOVI KONTROLERA: HTTP sloj se testira s lažnim servisima.
// Kontroleri koji primaju konkretnu klasu (KvizFasada, IzmjenaRacuna) dobivaju pravi objekt,
// a lažni su njegovi repozitoriji.
internal static class Kontroler
{
    // Postavlja prijavljenog korisnika (kao što to radi kolačić) bez stvarne autentifikacije
    public static T S<T>(T kontroler, int? korisnikId = null, bool admin = false) where T : ControllerBase
    {
        var claims = new List<Claim>();
        if (korisnikId is { } id)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, id.ToString()));
            claims.Add(new Claim(ClaimTypes.Name, "test"));
        }
        if (admin)
            claims.Add(new Claim(ClaimTypes.Role, "Admin"));

        kontroler.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) }
        };
        return kontroler;
    }

    public static KvizFasada Fasada(IKvizPodaci podaci) =>
        new(podaci,
            [new NasumicanOdabir(), new OdabirPoGreskama(podaci)],
            [new FlipCardSastavljac(), new AbcdSastavljac(), new UpisivanjeSastavljac(), new PovezivanjeSastavljac()],
            [new ProvjeraSamoprocjene(), new ProvjeraTeksta()],
            []);
}

public class FrazeControllerTests
{
    private readonly IFrazaServis servis = Substitute.For<IFrazaServis>();

    [Fact]
    public async Task Popis_SortiranjeJezikPrenosiSeKaoZastavica()
    {
        servis.PopisAsync(4, Arg.Any<UpitFraza>()).Returns(new List<FrazaPrikaz>());

        var r = await Kontroler.S(new FrazeController(servis), 4).Popis(1, "hi", "jezik");

        Assert.IsType<OkObjectResult>(r);
        await servis.Received(1).PopisAsync(4, new UpitFraza(1, "hi", true));
    }

    [Fact]
    public async Task Dodaj_Uspjeh_Created201()
    {
        servis.DodajAsync(4, Arg.Any<FrazaZahtjev>()).Returns(new RezultatDodavanja(10, null));

        var r = await Kontroler.S(new FrazeController(servis), 4).Dodaj(new FrazaZahtjev("a", "b", null, 1));

        Assert.Equal(201, Assert.IsAssignableFrom<ObjectResult>(r).StatusCode);
    }

    [Fact]
    public async Task Dodaj_Greska_BadRequest()
    {
        servis.DodajAsync(4, Arg.Any<FrazaZahtjev>()).Returns(new RezultatDodavanja(null, "Greška"));

        var r = await Kontroler.S(new FrazeController(servis), 4).Dodaj(new FrazaZahtjev("a", "b", null, 1));

        Assert.IsType<BadRequestObjectResult>(r);
    }

    [Theory]
    [InlineData(StatusIzmjene.NePostoji, typeof(NotFoundObjectResult))]
    [InlineData(StatusIzmjene.Neispravno, typeof(BadRequestObjectResult))]
    [InlineData(StatusIzmjene.Uspjeh, typeof(NoContentResult))]
    public async Task Uredi_MapiraStatusNaHttp(StatusIzmjene status, Type ocekivano)
    {
        servis.UrediAsync(4, 9, Arg.Any<FrazaZahtjev>()).Returns(new RezultatIzmjene(status, "x"));

        var r = await Kontroler.S(new FrazeController(servis), 4).Uredi(9, new FrazaZahtjev("a", "b", null, 1));

        Assert.IsType(ocekivano, r);
    }

    [Fact]
    public async Task Obrisi_PostojecaNoContent_NepostojecaNotFound()
    {
        servis.ObrisiAsync(4, 9).Returns(true);
        servis.ObrisiAsync(4, 10).Returns(false);
        var kontroler = Kontroler.S(new FrazeController(servis), 4);

        Assert.IsType<NoContentResult>(await kontroler.Obrisi(9));
        Assert.IsType<NotFoundObjectResult>(await kontroler.Obrisi(10));
    }
}

public class JeziciControllerTests
{
    [Fact]
    public async Task Popis_VracaOk()
    {
        var jezici = Substitute.For<IJezikCitanje>();
        jezici.SviAsync().Returns(new List<JezikPrikaz> { new(1, "Engleski") });

        var r = await Kontroler.S(new JeziciController(jezici), 1).Popis();

        Assert.IsType<OkObjectResult>(r);
    }
}

public class StatistikaControllerTests
{
    [Fact]
    public async Task Moja_VracaStatistikuKorisnika()
    {
        var statistika = Substitute.For<IStatistikaCitanje>();
        var nizovi = Substitute.For<INizUcenjaCitanje>();
        statistika.ZaKorisnikaAsync(7).Returns(new List<StatistikaPrikaz>());

        var r = await Kontroler.S(new StatistikaController(statistika, nizovi), 7).Moja();

        Assert.IsType<OkObjectResult>(r);
    }

    [Fact]
    public async Task Niz_VracaNizZaDanas()
    {
        var statistika = Substitute.For<IStatistikaCitanje>();
        var nizovi = Substitute.For<INizUcenjaCitanje>();
        nizovi.ZaKorisnikaAsync(7, Arg.Any<DateOnly>()).Returns(new NizPrikaz(2, 5));

        var r = await Kontroler.S(new StatistikaController(statistika, nizovi), 7).Niz();

        Assert.IsType<OkObjectResult>(r);
        await nizovi.Received(1).ZaKorisnikaAsync(7, DateOnly.FromDateTime(DateTime.Now));
    }
}
