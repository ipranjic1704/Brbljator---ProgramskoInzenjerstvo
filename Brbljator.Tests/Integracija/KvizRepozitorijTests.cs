using Brbljator.Models;
using Brbljator.Services.Fraze;
using Brbljator.Services.Kvizovi;
using Brbljator.Services.Prijava;
using Brbljator.Services.Statistike;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Tests.Integracija;

public class KvizRepozitorijIntegracijaTests : IDisposable
{
    private readonly TestBaza baza = new();
    private readonly KvizRepozitorij repo;

    public KvizRepozitorijIntegracijaTests() => repo = new KvizRepozitorij(baza.Db);
    public void Dispose() => baza.Dispose();

    [Fact]
    public async Task FrazeAsync_SamoAktivneFrazeZadanogKorisnikaIJezika()
    {
        var ana = await baza.KorisnikAsync();
        baza.Db.Fraze.AddRange(
            new Fraza { UserID = ana.IDUser, JezikID = 1, Tekst = "a", Znacenje = "a" },
            new Fraza { UserID = ana.IDUser, JezikID = 1, Tekst = "b", Znacenje = "b", Obrisana = true },
            new Fraza { UserID = ana.IDUser, JezikID = 2, Tekst = "c", Znacenje = "c" });
        await baza.Db.SaveChangesAsync();

        var fraze = await repo.FrazeAsync(ana.IDUser, 1);

        Assert.Equal("a", Assert.Single(fraze).Tekst);
    }

    [Fact]
    public async Task GreskePoFraziAsync_BrojiSamoNetocneOdgovore()
    {
        var ana = await baza.KorisnikAsync();
        var f1 = new Fraza { UserID = ana.IDUser, JezikID = 1, Tekst = "a", Znacenje = "a" };
        var f2 = new Fraza { UserID = ana.IDUser, JezikID = 1, Tekst = "b", Znacenje = "b" };
        baza.Db.Fraze.AddRange(f1, f2);
        var kviz = new Kviz { UserID = ana.IDUser, JezikID = 1, Tip = TipKviza.Upisivanje };
        kviz.Pitanja.Add(new KvizFraza { Fraza = f1, Tocno = false, RedniBroj = 1 });
        kviz.Pitanja.Add(new KvizFraza { Fraza = f2, Tocno = true, RedniBroj = 2 });
        baza.Db.Kvizovi.Add(kviz);
        await baza.Db.SaveChangesAsync();
        var drugi = new Kviz { UserID = ana.IDUser, JezikID = 1, Tip = TipKviza.Abcd };
        drugi.Pitanja.Add(new KvizFraza { FrazaID = f1.FrazaID, Tocno = false, RedniBroj = 1 });
        baza.Db.Kvizovi.Add(drugi);
        await baza.Db.SaveChangesAsync();

        var greske = await repo.GreskePoFraziAsync(ana.IDUser, 1);

        Assert.Equal(2, greske[f1.FrazaID]);
        Assert.False(greske.ContainsKey(f2.FrazaID));
    }

    [Fact]
    public async Task SPitanjimaAsync_UcitavaPitanjaIFrazeKorisnikaSamo()
    {
        var ana = await baza.KorisnikAsync("ana");
        var ivan = await baza.KorisnikAsync("ivan");
        var f = new Fraza { UserID = ana.IDUser, JezikID = 1, Tekst = "dog", Znacenje = "pas" };
        baza.Db.Fraze.Add(f);
        var kviz = new Kviz { UserID = ana.IDUser, JezikID = 1, Tip = TipKviza.FlipCard };
        kviz.Pitanja.Add(new KvizFraza { Fraza = f, RedniBroj = 1 });
        baza.Db.Kvizovi.Add(kviz);
        await baza.Db.SaveChangesAsync();
        baza.Db.ChangeTracker.Clear();

        var svoj = await repo.SPitanjimaAsync(kviz.KvizID, ana.IDUser);
        var tudji = await repo.SPitanjimaAsync(kviz.KvizID, ivan.IDUser);

        Assert.NotNull(svoj);
        Assert.Equal("pas", svoj!.Pitanja.Single().Fraza.Znacenje);   // Include + ThenInclude
        Assert.Null(tudji);
    }

    [Fact]
    public async Task DodajAsync_SpremaKvizIJegovaPitanja()
    {
        var ana = await baza.KorisnikAsync();
        var f = new Fraza { UserID = ana.IDUser, JezikID = 1, Tekst = "dog", Znacenje = "pas" };
        baza.Db.Fraze.Add(f);
        await baza.Db.SaveChangesAsync();
        var kviz = new Kviz { UserID = ana.IDUser, JezikID = 1, Tip = TipKviza.Povezivanje };
        kviz.Pitanja.Add(new KvizFraza { FrazaID = f.FrazaID, RedniBroj = 1 });

        await repo.DodajAsync(kviz);

        baza.Db.ChangeTracker.Clear();
        var spremljen = await baza.Db.Kvizovi.Include(k => k.Pitanja).SingleAsync(k => k.KvizID == kviz.KvizID);
        Assert.Equal(TipKviza.Povezivanje, spremljen.Tip);
        Assert.Single(spremljen.Pitanja);
    }

    [Fact]
    public async Task ZapocniTransakcijuAsync_VracaAktivnuTransakciju()
    {
        await using var transakcija = await repo.ZapocniTransakcijuAsync();

        Assert.NotNull(transakcija);
        await transakcija.RollbackAsync();
    }

    [Fact]
    public async Task SpremiAsync_PersistiraPromjenu()
    {
        var ana = await baza.KorisnikAsync();
        var kviz = new Kviz { UserID = ana.IDUser, JezikID = 1, Tip = TipKviza.Abcd };
        baza.Db.Kvizovi.Add(kviz);

        await repo.SpremiAsync();

        Assert.True(kviz.KvizID > 0);
    }
}
