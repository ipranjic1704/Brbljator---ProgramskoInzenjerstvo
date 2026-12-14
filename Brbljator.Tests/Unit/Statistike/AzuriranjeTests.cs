using Brbljator.Models;
using Brbljator.Services.Statistike;
using NSubstitute;

namespace Brbljator.Tests.Unit.Statistike;

// UNIT TESTOVI OBSERVER pretplatnika na završen kviz. Pisanje u bazu je zamijenjeno lažnim objektom.
public class AzuriranjeStatistikeTests
{
    [Fact]
    public async Task ObradiAsync_ZapisujeBrojPitanjaITocnihIzKviza()
    {
        var statistika = Substitute.For<IStatistikaPisanje>();
        var kviz = new Kviz
        {
            UserID = 7,
            JezikID = 2,
            Pitanja =
            [
                new KvizFraza { FrazaID = 1, Tocno = true },
                new KvizFraza { FrazaID = 2, Tocno = false },
                new KvizFraza { FrazaID = 3, Tocno = true }
            ]
        };

        await new AzuriranjeStatistike(statistika).ObradiAsync(kviz);

        await statistika.Received(1).ZabiljeziKvizAsync(7, 2, 3, 2);
    }
}

public class AzuriranjeNizaUcenjaTests
{
    private readonly INizUcenjaPisanje nizovi = Substitute.For<INizUcenjaPisanje>();
    private static readonly DateOnly Danas = DateOnly.FromDateTime(DateTime.Now);
    private static readonly Kviz Kviz = new() { UserID = 7, JezikID = 1 };

    [Fact]
    public async Task ObradiAsync_PrviKvizKorisnika_PocinjeNizOdJedan()
    {
        var niz = new NizUcenja { UserID = 7 };
        nizovi.NadjiIliStvoriAsync(7).Returns(niz);

        await new AzuriranjeNizaUcenja(nizovi).ObradiAsync(Kviz);

        Assert.Equal(1, niz.TrenutniNiz);
        Assert.Equal(1, niz.NajduljiNiz);
        Assert.Equal(Danas, niz.ZadnjiDan);
        await nizovi.Received(1).SpremiAsync();
    }

    [Fact]
    public async Task ObradiAsync_VecUracunatDanas_NeMijenjaNiSprema()
    {
        var niz = new NizUcenja { UserID = 7, TrenutniNiz = 4, NajduljiNiz = 4, ZadnjiDan = Danas };
        nizovi.NadjiIliStvoriAsync(7).Returns(niz);

        await new AzuriranjeNizaUcenja(nizovi).ObradiAsync(Kviz);

        Assert.Equal(4, niz.TrenutniNiz);
        await nizovi.DidNotReceive().SpremiAsync();
    }

    [Fact]
    public async Task ObradiAsync_JucerUcio_ProduljujeNiz()
    {
        var niz = new NizUcenja { UserID = 7, TrenutniNiz = 4, NajduljiNiz = 4, ZadnjiDan = Danas.AddDays(-1) };
        nizovi.NadjiIliStvoriAsync(7).Returns(niz);

        await new AzuriranjeNizaUcenja(nizovi).ObradiAsync(Kviz);

        Assert.Equal(5, niz.TrenutniNiz);
        Assert.Equal(5, niz.NajduljiNiz);
        Assert.Equal(Danas, niz.ZadnjiDan);
    }

    [Fact]
    public async Task ObradiAsync_PrekidNiza_ResetiraNaJedan_ALiNajduljiOstaje()
    {
        var niz = new NizUcenja { UserID = 7, TrenutniNiz = 3, NajduljiNiz = 9, ZadnjiDan = Danas.AddDays(-3) };
        nizovi.NadjiIliStvoriAsync(7).Returns(niz);

        await new AzuriranjeNizaUcenja(nizovi).ObradiAsync(Kviz);

        Assert.Equal(1, niz.TrenutniNiz);
        Assert.Equal(9, niz.NajduljiNiz);
    }
}
