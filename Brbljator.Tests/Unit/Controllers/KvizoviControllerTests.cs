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

public class KvizoviControllerTests
{
    private readonly IKvizPodaci podaci = Substitute.For<IKvizPodaci>();

    private KvizoviController Kontroler_() => Kontroler.S(new KvizoviController(Kontroler.Fasada(podaci)), 7);

    [Fact]
    public async Task Novi_Greska_BadRequest()
    {
        var r = await Kontroler_().Novi(new NoviKvizZahtjev(null, 1, null, null));

        Assert.IsType<BadRequestObjectResult>(r);
    }

    [Fact]
    public async Task Novi_Uspjeh_Created201()
    {
        podaci.FrazeAsync(7, 1).Returns(new List<Fraza>
        {
            new() { FrazaID = 1, UserID = 7, JezikID = 1, Tekst = "dog", Znacenje = "pas" }
        });

        var r = await Kontroler_().Novi(new NoviKvizZahtjev(TipKviza.FlipCard, 1, 1, null));

        Assert.Equal(201, Assert.IsAssignableFrom<ObjectResult>(r).StatusCode);
    }

    [Fact]
    public async Task Odgovori_NePostoji_NotFound()
    {
        podaci.SPitanjimaAsync(1, 7).Returns((Kviz?)null);

        var r = await Kontroler_().Odgovori(1, new OdgovorZahtjev(1, "x", null));

        Assert.IsType<NotFoundObjectResult>(r);
    }

    [Fact]
    public async Task Odgovori_VecOdgovoreno_Conflict()
    {
        var f = new Fraza { FrazaID = 1, UserID = 7, JezikID = 1, Tekst = "dog", Znacenje = "pas" };
        podaci.SPitanjimaAsync(1, 7).Returns(new Kviz
        {
            KvizID = 1, UserID = 7, JezikID = 1, Tip = TipKviza.Upisivanje,
            Pitanja = [new KvizFraza { KvizID = 1, FrazaID = 1, Fraza = f, Tocno = true }]
        });

        var r = await Kontroler_().Odgovori(1, new OdgovorZahtjev(1, "pas", null));

        Assert.IsType<ConflictObjectResult>(r);
    }

    [Fact]
    public async Task Odgovori_NeispravanUnos_BadRequest()
    {
        var f = new Fraza { FrazaID = 1, UserID = 7, JezikID = 1, Tekst = "dog", Znacenje = "pas" };
        podaci.SPitanjimaAsync(1, 7).Returns(new Kviz
        {
            KvizID = 1, UserID = 7, JezikID = 1, Tip = TipKviza.FlipCard,
            Pitanja = [new KvizFraza { KvizID = 1, FrazaID = 1, Fraza = f }]
        });
        podaci.FrazeAsync(7, 1).Returns(new List<Fraza> { f });

        var r = await Kontroler_().Odgovori(1, new OdgovorZahtjev(1, null, null));

        Assert.IsType<BadRequestObjectResult>(r);
    }

    [Fact]
    public async Task Odgovori_Uspjeh_Ok()
    {
        var f = new Fraza { FrazaID = 1, UserID = 7, JezikID = 1, Tekst = "dog", Znacenje = "pas" };
        podaci.SPitanjimaAsync(1, 7).Returns(new Kviz
        {
            KvizID = 1, UserID = 7, JezikID = 1, Tip = TipKviza.Upisivanje,
            Pitanja = [new KvizFraza { KvizID = 1, FrazaID = 1, Fraza = f }]
        });
        podaci.FrazeAsync(7, 1).Returns(new List<Fraza> { f });
        podaci.ZapocniTransakcijuAsync().Returns(Task.FromResult(Substitute.For<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction>()));

        var r = await Kontroler_().Odgovori(1, new OdgovorZahtjev(1, "pas", null));

        Assert.IsType<OkObjectResult>(r);
    }

    [Fact]
    public async Task Rezultat_NePostoji_NotFound_InaceOk()
    {
        podaci.SPitanjimaAsync(1, 7).Returns((Kviz?)null);
        Assert.IsType<NotFoundObjectResult>(await Kontroler_().Rezultat(1));

        podaci.SPitanjimaAsync(2, 7).Returns(new Kviz { KvizID = 2, UserID = 7, JezikID = 1, Tip = TipKviza.Abcd });
        Assert.IsType<OkObjectResult>(await Kontroler_().Rezultat(2));
    }
}
