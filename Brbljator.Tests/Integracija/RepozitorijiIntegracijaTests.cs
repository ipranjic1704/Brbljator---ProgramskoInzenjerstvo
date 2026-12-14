using Brbljator.Models;
using Brbljator.Services.Fraze;
using Brbljator.Services.Kvizovi;
using Brbljator.Services.Prijava;
using Brbljator.Services.Statistike;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Tests.Integracija;

// INTEGRACIJSKI TESTOVI repozitorija: pravi EF Core + SQLite, bez mockova.
// Provjeravaju da upiti doista rade nad bazom (filteri, sortiranje, spremanje, jedinstvenost).
public class FrazaRepozitorijIntegracijaTests : IDisposable
{
    private readonly TestBaza baza = new();
    private readonly FrazaRepozitorij repo;

    public FrazaRepozitorijIntegracijaTests()
    {
        repo = new FrazaRepozitorij(baza.Db);
    }

    public void Dispose() => baza.Dispose();

    private async Task<Fraza> DodajAsync(int userId, string tekst, string znacenje, int jezik = 1, bool obrisana = false)
    {
        var f = new Fraza { UserID = userId, JezikID = jezik, Tekst = tekst, Znacenje = znacenje, Obrisana = obrisana };
        await repo.DodajAsync(f);
        return f;
    }

    [Fact]
    public async Task ZaKorisnikaAsync_VracaSamoAktivneFrazeTogKorisnika()
    {
        var ana = await baza.KorisnikAsync("ana");
        var ivan = await baza.KorisnikAsync("ivan");
        await DodajAsync(ana.IDUser, "dog", "pas");
        await DodajAsync(ana.IDUser, "old", "stara", obrisana: true);
        await DodajAsync(ivan.IDUser, "cat", "mačka");

        var fraze = await repo.ZaKorisnikaAsync(ana.IDUser);

        var jedna = Assert.Single(fraze);
        Assert.Equal("dog", jedna.Tekst);
        Assert.Equal("Engleski", jedna.Jezik);   // JOIN na tablicu Jezik
    }

    [Fact]
    public async Task ZaKorisnikaAsync_NajnovijePrve()
    {
        var ana = await baza.KorisnikAsync();
        var stara = await DodajAsync(ana.IDUser, "a", "a");
        stara.DatumUnosa = DateTime.UtcNow.AddDays(-2);
        await repo.SpremiAsync();
        await DodajAsync(ana.IDUser, "b", "b");

        var fraze = await repo.ZaKorisnikaAsync(ana.IDUser);

        Assert.Equal(new[] { "b", "a" }, fraze.Select(f => f.Tekst).ToArray());
    }

    [Fact]
    public async Task ParoviAsync_FiltriraPoKorisnikuIJezikuIBrisanima()
    {
        var ana = await baza.KorisnikAsync();
        var a = await DodajAsync(ana.IDUser, "dog", "pas", jezik: 1);
        await DodajAsync(ana.IDUser, "hund", "pas", jezik: 2);
        await DodajAsync(ana.IDUser, "x", "y", jezik: 1, obrisana: true);

        var parovi = await repo.ParoviAsync(ana.IDUser, 1);

        var par = Assert.Single(parovi);
        Assert.Equal(a.FrazaID, par.Id);
    }

    [Fact]
    public async Task ZaIzmjenuAsync_TuđaFrazaIliObrisanaNisuVidljive()
    {
        var ana = await baza.KorisnikAsync("ana");
        var ivan = await baza.KorisnikAsync("ivan");
        var tudja = await DodajAsync(ivan.IDUser, "dog", "pas");
        var obrisana = await DodajAsync(ana.IDUser, "cat", "mačka", obrisana: true);

        Assert.Null(await repo.ZaIzmjenuAsync(ana.IDUser, tudja.FrazaID));
        Assert.Null(await repo.ZaIzmjenuAsync(ana.IDUser, obrisana.FrazaID));
    }

    [Fact]
    public async Task SpremiAsync_SpremaIzmjenuPracenogEntiteta()
    {
        var ana = await baza.KorisnikAsync();
        var f = await DodajAsync(ana.IDUser, "dog", "pas");

        var zaIzmjenu = await repo.ZaIzmjenuAsync(ana.IDUser, f.FrazaID);
        zaIzmjenu!.Znacenje = "pseto";
        await repo.SpremiAsync();

        baza.Db.ChangeTracker.Clear();
        Assert.Equal("pseto", (await baza.Db.Fraze.FindAsync(f.FrazaID))!.Znacenje);
    }
}

public class JezikRepozitorijIntegracijaTests : IDisposable
{
    private readonly TestBaza baza = new();
    public void Dispose() => baza.Dispose();

    [Fact]
    public async Task SviAsync_VracaSvePocetneJezikeAbecedno()
    {
        var jezici = await new JezikRepozitorij(baza.Db).SviAsync();

        Assert.Equal(5, jezici.Count);
        Assert.Equal(jezici.Select(j => j.Naziv).OrderBy(n => n, StringComparer.Ordinal), jezici.Select(j => j.Naziv));
        Assert.Contains(jezici, j => j.Naziv == "Engleski");
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(99, false)]
    public async Task PostojiAsync_ProvjeravaBazu(int id, bool ocekivano) =>
        Assert.Equal(ocekivano, await new JezikRepozitorij(baza.Db).PostojiAsync(id));
}

public class StatistikaRepozitorijIntegracijaTests : IDisposable
{
    private readonly TestBaza baza = new();
    private readonly StatistikaRepozitorij repo;

    public StatistikaRepozitorijIntegracijaTests() => repo = new StatistikaRepozitorij(baza.Db);
    public void Dispose() => baza.Dispose();

    [Fact]
    public async Task ZabiljeziKvizAsync_PrviPutStvaraRedakPaDodajeVrijednosti()
    {
        var ana = await baza.KorisnikAsync();

        await repo.ZabiljeziKvizAsync(ana.IDUser, 1, 10, 7);
        await repo.ZabiljeziKvizAsync(ana.IDUser, 1, 5, 2);

        var s = await baza.Db.Statistike.SingleAsync(x => x.UserID == ana.IDUser && x.JezikID == 1);
        Assert.Equal(2, s.BrojKvizova);
        Assert.Equal(15, s.BrojPitanja);
        Assert.Equal(9, s.BrojTocnih);
    }

    [Fact]
    public async Task ZaKorisnikaAsync_VracaPoJezikuAbecedno()
    {
        var ana = await baza.KorisnikAsync();
        await repo.ZabiljeziKvizAsync(ana.IDUser, 2, 1, 1);   // Njemački
        await repo.ZabiljeziKvizAsync(ana.IDUser, 1, 1, 0);   // Engleski

        var popis = await repo.ZaKorisnikaAsync(ana.IDUser);

        Assert.Equal(new[] { "Engleski", "Njemački" }, popis.Select(p => p.Jezik).ToArray());
    }
}

public class NizUcenjaRepozitorijIntegracijaTests : IDisposable
{
    private readonly TestBaza baza = new();
    private readonly NizUcenjaRepozitorij repo;
    private static readonly DateOnly Danas = DateOnly.FromDateTime(DateTime.Now);

    public NizUcenjaRepozitorijIntegracijaTests() => repo = new NizUcenjaRepozitorij(baza.Db);
    public void Dispose() => baza.Dispose();

    [Fact]
    public async Task ZaKorisnikaAsync_BezZapisa_SveNule()
    {
        var ana = await baza.KorisnikAsync();

        var n = await repo.ZaKorisnikaAsync(ana.IDUser, Danas);

        Assert.Equal(new NizPrikaz(0, 0), n);
    }

    [Theory]
    [InlineData(0, true)]    // danas
    [InlineData(1, true)]    // jučer, niz je još živ
    [InlineData(2, false)]   // prekinut
    public async Task ZaKorisnikaAsync_TrenutniNizSamoAkoJeAktivan(int daniUnazad, bool aktivan)
    {
        var ana = await baza.KorisnikAsync();
        baza.Db.NizoviUcenja.Add(new NizUcenja
        {
            UserID = ana.IDUser, TrenutniNiz = 4, NajduljiNiz = 6, ZadnjiDan = Danas.AddDays(-daniUnazad)
        });
        await baza.Db.SaveChangesAsync();

        var n = await repo.ZaKorisnikaAsync(ana.IDUser, Danas);

        Assert.Equal(aktivan ? 4 : 0, n.Trenutni);
        Assert.Equal(6, n.Najdulji);
    }

    [Fact]
    public async Task NadjiIliStvoriAsync_StvaraNoviZapisKojiSeSpremaSpremi()
    {
        var ana = await baza.KorisnikAsync();

        var niz = await repo.NadjiIliStvoriAsync(ana.IDUser);
        niz.TrenutniNiz = 1;
        await repo.SpremiAsync();

        baza.Db.ChangeTracker.Clear();
        Assert.Equal(1, (await baza.Db.NizoviUcenja.FindAsync(ana.IDUser))!.TrenutniNiz);
    }

    [Fact]
    public async Task NadjiIliStvoriAsync_PostojeciVracaIsti()
    {
        var ana = await baza.KorisnikAsync();
        baza.Db.NizoviUcenja.Add(new NizUcenja { UserID = ana.IDUser, TrenutniNiz = 3 });
        await baza.Db.SaveChangesAsync();
        baza.Db.ChangeTracker.Clear();

        var niz = await repo.NadjiIliStvoriAsync(ana.IDUser);

        Assert.Equal(3, niz.TrenutniNiz);
    }
}
