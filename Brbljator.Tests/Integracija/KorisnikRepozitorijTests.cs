using Brbljator.Models;
using Brbljator.Services.Fraze;
using Brbljator.Services.Kvizovi;
using Brbljator.Services.Prijava;
using Brbljator.Services.Statistike;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Tests.Integracija;

public class KorisnikRepozitorijIntegracijaTests : IDisposable
{
    private readonly TestBaza baza = new();
    private readonly KorisnikRepozitorij repo;

    public KorisnikRepozitorijIntegracijaTests() => repo = new KorisnikRepozitorij(baza.Db);
    public void Dispose() => baza.Dispose();

    [Fact]
    public async Task NadjiAsync_PoImenuIliEmailu()
    {
        await baza.KorisnikAsync("ana");

        Assert.NotNull(await repo.NadjiAsync("ana"));
        Assert.NotNull(await repo.NadjiAsync("ana@mail.hr"));
        Assert.Null(await repo.NadjiAsync("nitko"));
    }

    [Fact]
    public async Task NadjiAsync_PoIdu()
    {
        var ana = await baza.KorisnikAsync();

        Assert.Equal(ana.IDUser, (await repo.NadjiAsync(ana.IDUser))!.IDUser);
        Assert.Null(await repo.NadjiAsync(12345));
    }

    [Fact]
    public async Task SviAsync_AbecedniPopisSDetaljima()
    {
        await baza.KorisnikAsync("zoran");
        await baza.KorisnikAsync("ana", admin: true);

        var popis = await repo.SviAsync();

        Assert.Equal(new[] { "ana", "zoran" }, popis.Select(k => k.KorisnickoIme).ToArray());
        Assert.True(popis[0].IsAdmin);
    }

    [Fact]
    public async Task PostaviBlokiranAsync_PostojeciIliNepostojeci()
    {
        var ana = await baza.KorisnikAsync();

        Assert.True(await repo.PostaviBlokiranAsync(ana.IDUser, true));
        Assert.True((await repo.NadjiAsync(ana.IDUser))!.Blokiran);
        Assert.False(await repo.PostaviBlokiranAsync(999, true));
    }

    [Theory]
    [InlineData("ANA", true)]     // bez obzira na velika i mala slova
    [InlineData("ivan", false)]
    public async Task ImeZauzetoAsync_CaseInsensitive(string ime, bool ocekivano)
    {
        var ana = await baza.KorisnikAsync("ana");

        Assert.Equal(ocekivano, await repo.ImeZauzetoAsync(ime, osimId: 0));
        // Isti korisnik se ne smatra zauzećem vlastitog imena
        Assert.False(await repo.ImeZauzetoAsync(ime, osimId: ana.IDUser));
    }

    [Fact]
    public async Task EmailZauzetAsync_CaseInsensitive()
    {
        await baza.KorisnikAsync("ana");

        Assert.True(await repo.EmailZauzetAsync("ANA@MAIL.HR", osimId: 0));
        Assert.False(await repo.EmailZauzetAsync("drugi@mail.hr", osimId: 0));
    }

    [Fact]
    public async Task SpremiAsync_NovogDodajeIPostojeciSpremaIzmjenu()
    {
        var novi = new Korisnik { KorisnickoIme = "ivan", Email = "ivan@mail.hr", LozinkaHash = "h" };
        await repo.SpremiAsync(novi);
        Assert.True(novi.IDUser > 0);

        novi.Email = "promijenjen@mail.hr";
        await repo.SpremiAsync(novi);

        baza.Db.ChangeTracker.Clear();
        Assert.Equal("promijenjen@mail.hr", (await baza.Db.Korisnici.FindAsync(novi.IDUser))!.Email);
    }
}
