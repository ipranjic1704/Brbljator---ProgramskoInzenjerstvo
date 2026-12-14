using Brbljator.Data;
using Brbljator.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Brbljator.Tests.Integracija.Data;

// INTEGRACIJSKI TESTOVI sloja podataka: BrbljatorDbContext, NadopunaBaze i PocetniPodaci nad pravom bazom.
public class BrbljatorDbContextIntegracijaTests : IDisposable
{
    private readonly TestBaza baza = new();
    public void Dispose() => baza.Dispose();

    [Fact]
    public void Model_ImaSvojeTablice()
    {
        var tablice = baza.Db.Model.GetEntityTypes().Select(e => e.GetTableName()).ToHashSet();

        Assert.Contains("Korisnik", tablice);
        Assert.Contains("Fraza", tablice);
        Assert.Contains("Kviz", tablice);
        Assert.Contains("KvizFraza", tablice);
        Assert.Contains("Statistika", tablice);
        Assert.Contains("NizUcenja", tablice);
    }

    [Fact]
    public async Task KorisnickoImeMoraBitiJedinstveno()
    {
        await baza.KorisnikAsync("ana");

        baza.Db.Korisnici.Add(new Korisnik { KorisnickoIme = "ana", Email = "drugi@mail.hr", LozinkaHash = "h" });

        await Assert.ThrowsAsync<DbUpdateException>(() => baza.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Tip_SpremaSeKaoTekst()
    {
        var ana = await baza.KorisnikAsync();
        var jezik = await baza.Db.Jezici.FirstAsync();
        baza.Db.Kvizovi.Add(new Kviz { UserID = ana.IDUser, JezikID = jezik.JezikID, Tip = TipKviza.Abcd });
        await baza.Db.SaveChangesAsync();

        var sirovo = await baza.Db.Database
            .SqlQueryRaw<string>("SELECT Tip AS Value FROM Kviz")
            .SingleAsync();

        Assert.Equal("Abcd", sirovo);
    }

    [Fact]
    public async Task BrisanjeKorisnika_BriseNjegoveFrazeKaskadno()
    {
        var ana = await baza.KorisnikAsync();
        baza.Db.Fraze.Add(new Fraza { UserID = ana.IDUser, JezikID = 1, Tekst = "a", Znacenje = "b" });
        await baza.Db.SaveChangesAsync();

        baza.Db.Korisnici.Remove(ana);
        await baza.Db.SaveChangesAsync();

        Assert.Empty(await baza.Db.Fraze.ToListAsync());
    }

    [Fact]
    public async Task BrisanjeJezika_OgranicenjeJeZapisanoUShemi()
    {
        // Model kaže Restrict (jezik se ne briše dok ima fraza). Provjeravamo shemu u bazi;
        // sama provjera stranih ključeva ovisi o PRAGMA foreign_keys u SQLite-u.
        var pravila = await baza.Db.Database
            .SqlQueryRaw<string>("SELECT on_delete AS Value FROM pragma_foreign_key_list('Fraza') WHERE \"from\" = 'JezikID'")
            .ToListAsync();

        Assert.Equal(new[] { "RESTRICT" }, pravila);
    }

    [Fact]
    public async Task PocetniJezici_SuSeZasijani()
    {
        Assert.Equal(5, await baza.Db.Jezici.CountAsync());
    }
}

// Datoteka baze na disku, jer NadopunaBaze radi na postojećoj bazi
public class NadopunaBazeIntegracijaTests : IDisposable
{
    private readonly string putanja = Path.Combine(Path.GetTempPath(), $"brbljator-nadopuna-{Guid.NewGuid():N}.db");
    private string Veza => $"Data Source={putanja};Pooling=False";

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { File.Delete(putanja); } catch (IOException) { }
    }

    private BrbljatorDbContext Kontekst()
    {
        var opcije = new DbContextOptionsBuilder<BrbljatorDbContext>().UseSqlite(Veza).Options;
        return new BrbljatorDbContext(opcije);
    }

    [Fact]
    public void NovaBaza_StvaraSveTablice()
    {
        using var db = Kontekst();

        NadopunaBaze.Pripremi(db, NullLogger.Instance);

        Assert.True(TablicaPostoji(db, "Statistika"));
        Assert.True(TablicaPostoji(db, "NizUcenja"));
    }

    [Fact]
    public void StaraBaza_DobivaSamoNedostajuceTablice_ALiPostojeciPodaciOstaju()
    {
        using (var db = Kontekst())
        {
            db.Database.EnsureCreated();
            db.Korisnici.Add(new Korisnik { KorisnickoIme = "ana", Email = "a@b.hr", LozinkaHash = "h" });
            db.SaveChanges();

            // Simulacija stare baze: nema tablica koje su dodane kasnije
            db.Database.ExecuteSqlRaw("DROP TABLE NizUcenja");
            db.Database.ExecuteSqlRaw("DROP TABLE Statistika");
        }

        using (var db = Kontekst())
        {
            NadopunaBaze.Pripremi(db, NullLogger.Instance);

            Assert.True(TablicaPostoji(db, "NizUcenja"));
            Assert.True(TablicaPostoji(db, "Statistika"));
            Assert.Equal("ana", db.Korisnici.Single().KorisnickoIme);
        }
    }

    [Fact]
    public void VecNadopunjenaBaza_NePromijeniNista()
    {
        using (var db = Kontekst())
        {
            db.Database.EnsureCreated();
        }

        using var ponovno = Kontekst();
        NadopunaBaze.Pripremi(ponovno, NullLogger.Instance);

        Assert.Equal(5, ponovno.Jezici.Count());
    }

    private static bool TablicaPostoji(BrbljatorDbContext db, string ime) =>
        db.Database.SqlQueryRaw<string>("SELECT name AS Value FROM sqlite_master WHERE type = 'table'")
            .ToList()
            .Any(t => string.Equals(t, ime, StringComparison.OrdinalIgnoreCase));
}

public class PocetniPodaciIntegracijaTests : IDisposable
{
    private readonly TestBaza baza = new();
    public void Dispose() => baza.Dispose();

    [Fact]
    public void Dodaj_StvaraAdminaITestnogKorisnika()
    {
        PocetniPodaci.Dodaj(baza.Db);

        var admin = baza.Db.Korisnici.Single(k => k.KorisnickoIme == "admin");
        var test = baza.Db.Korisnici.Single(k => k.KorisnickoIme == "test");
        Assert.True(admin.IsAdmin);
        Assert.False(test.IsAdmin);
        Assert.NotEqual("admin123", admin.LozinkaHash);   // lozinka je hashirana
    }

    [Fact]
    public void Dodaj_VecPostojeciKorisnici_NePonavlja()
    {
        PocetniPodaci.Dodaj(baza.Db);
        PocetniPodaci.Dodaj(baza.Db);

        Assert.Equal(2, baza.Db.Korisnici.Count());
    }
}
