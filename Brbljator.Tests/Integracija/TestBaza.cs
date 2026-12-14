using Brbljator.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Tests.Integracija;

// Pomoćna klasa za integracijske testove: prava SQLite baza u memoriji, bez ikakvih mockova.
// Veza mora ostati otvorena jer SQLite memorijska baza nestaje kad se zatvori zadnja veza.
public sealed class TestBaza : IDisposable
{
    private readonly SqliteConnection veza;

    public BrbljatorDbContext Db { get; }

    public TestBaza()
    {
        veza = new SqliteConnection("Data Source=:memory:");
        veza.Open();

        var opcije = new DbContextOptionsBuilder<BrbljatorDbContext>()
            .UseSqlite(veza)
            .Options;

        Db = new BrbljatorDbContext(opcije);

        // Stvara sve tablice i početne jezike (HasData u BrbljatorDbContext)
        Db.Database.EnsureCreated();
    }

    // Dodaje korisnika i vraća ga; ime i e-mail se zadaju da se testovi mogu čitati
    public async Task<Brbljator.Models.Korisnik> KorisnikAsync(string ime = "ana", bool admin = false)
    {
        var korisnik = new Brbljator.Models.Korisnik
        {
            KorisnickoIme = ime,
            Email = $"{ime}@mail.hr",
            LozinkaHash = "hash",
            IsAdmin = admin
        };
        Db.Korisnici.Add(korisnik);
        await Db.SaveChangesAsync();
        return korisnik;
    }

    public void Dispose()
    {
        Db.Dispose();
        veza.Dispose();
    }
}
