using System.Net;
using System.Net.Http.Json;
using Brbljator.Tests.Integracija.Api;

namespace Brbljator.Tests.Integracija.Api;

// INTEGRACIJSKI TESTOVI API-ja: pravi HTTP zahtjevi, prava prijava kolačićem, prava baza.
// Ovo pokriva AuthController, FrazeController, JeziciController, KvizoviController,
// ProfilController, StatistikaController i AdminController, te njihove servise i repozitorije.

public class FrazeApiTests(AplikacijaFabrika f) : ApiTestBaza(f)
{
    [Fact]
    public async Task BezPrijave_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Anonimni().GetAsync("/api/fraze")).StatusCode);
    }

    [Fact]
    public async Task DodajPopisUrediObrisi_RadiKrozHttp()
    {
        var klijent = await NoviKorisnikAsync();

        var dodaj = await klijent.PostAsJsonAsync("/api/fraze", new { tekst = "dog", znacenje = "pas", situacija = "park", jezikId = 1 });
        Assert.Equal(HttpStatusCode.Created, dodaj.StatusCode);
        var id = (await TijeloAsync(dodaj)).GetProperty("id").GetInt32();

        var popis = await TijeloAsync(await klijent.GetAsync("/api/fraze"));
        Assert.Equal("dog", popis[0].GetProperty("tekst").GetString());
        Assert.Equal("Engleski", popis[0].GetProperty("jezik").GetString());

        var uredi = await klijent.PutAsJsonAsync($"/api/fraze/{id}", new { tekst = "dog", znacenje = "pseto", situacija = (string?)null, jezikId = 1 });
        Assert.Equal(HttpStatusCode.NoContent, uredi.StatusCode);

        var obrisi = await klijent.DeleteAsync($"/api/fraze/{id}");
        Assert.Equal(HttpStatusCode.NoContent, obrisi.StatusCode);
        Assert.Equal(0, (await TijeloAsync(await klijent.GetAsync("/api/fraze"))).GetArrayLength());
    }

    [Fact]
    public async Task SortiranjeIPretragaPremaParametrima()
    {
        var klijent = await NoviKorisnikAsync();
        await klijent.PostAsJsonAsync("/api/fraze", new { tekst = "cat", znacenje = "mačka", jezikId = 1 });
        await klijent.PostAsJsonAsync("/api/fraze", new { tekst = "Hund", znacenje = "pas", jezikId = 2 });

        var pretraga = await TijeloAsync(await klijent.GetAsync("/api/fraze?pretraga=PAS"));
        var poJeziku = await TijeloAsync(await klijent.GetAsync("/api/fraze?jezikId=1&sortiranje=jezik"));

        Assert.Equal(1, pretraga.GetArrayLength());
        Assert.Equal(1, poJeziku.GetArrayLength());
    }

    [Fact]
    public async Task TudjaFrazaSeNeMozeUrediti_404()
    {
        var vlasnik = await NoviKorisnikAsync();
        var drugi = await NoviKorisnikAsync();
        var id = (await TijeloAsync(await vlasnik.PostAsJsonAsync("/api/fraze",
            new { tekst = "dog", znacenje = "pas", jezikId = 1 }))).GetProperty("id").GetInt32();

        var r = await drugi.PutAsJsonAsync($"/api/fraze/{id}", new { tekst = "x", znacenje = "y", jezikId = 1 });

        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
    }

    [Fact]
    public async Task NeispravnaFraza_400()
    {
        var klijent = await NoviKorisnikAsync();

        var r = await klijent.PostAsJsonAsync("/api/fraze", new { tekst = "", znacenje = "pas", jezikId = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}

public class JeziciApiTests(AplikacijaFabrika f) : ApiTestBaza(f)
{
    [Fact]
    public async Task Popis_VracaPetPocetnihJezika()
    {
        var klijent = await NoviKorisnikAsync();

        var jezici = await TijeloAsync(await klijent.GetAsync("/api/jezici"));

        Assert.Equal(5, jezici.GetArrayLength());
    }
}

public class StatistikaApiTests(AplikacijaFabrika f) : ApiTestBaza(f)
{
    [Fact]
    public async Task NovKorisnik_PrazanPopisINizNula()
    {
        var klijent = await NoviKorisnikAsync();

        Assert.Equal(0, (await TijeloAsync(await klijent.GetAsync("/api/statistika"))).GetArrayLength());
        var niz = await TijeloAsync(await klijent.GetAsync("/api/statistika/niz"));
        Assert.Equal(0, niz.GetProperty("trenutni").GetInt32());
    }
}
