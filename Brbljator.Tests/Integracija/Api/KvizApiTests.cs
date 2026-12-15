using System.Net;
using System.Net.Http.Json;
using Brbljator.Tests.Integracija.Api;

namespace Brbljator.Tests.Integracija.Api;

// INTEGRACIJSKI TESTOVI API-ja: pravi HTTP zahtjevi, prava prijava kolačićem, prava baza.
// Ovo pokriva AuthController, FrazeController, JeziciController, KvizoviController,
// ProfilController, StatistikaController i AdminController, te njihove servise i repozitorije.

public class KvizApiTests(AplikacijaFabrika f) : ApiTestBaza(f)
{
    [Fact]
    public async Task CijeliKviz_OdDodavanjaFrazeDoStatistike()
    {
        var klijent = await NoviKorisnikAsync();
        await klijent.PostAsJsonAsync("/api/fraze", new { tekst = "dog", znacenje = "pas", jezikId = 1 });

        var kviz = await klijent.PostAsJsonAsync("/api/kvizovi", new { tip = "FlipCard", jezikId = 1, brojPitanja = 1 });
        Assert.Equal(HttpStatusCode.Created, kviz.StatusCode);
        var tijelo = await TijeloAsync(kviz);
        var kvizId = tijelo.GetProperty("id").GetInt32();
        var frazaId = tijelo.GetProperty("pitanja")[0].GetProperty("frazaId").GetInt32();

        var odgovor = await TijeloAsync(await klijent.PostAsJsonAsync($"/api/kvizovi/{kvizId}/odgovori",
            new { frazaID = frazaId, znam = true }));

        Assert.True(odgovor.GetProperty("zavrsen").GetBoolean());

        var rezultat = await TijeloAsync(await klijent.GetAsync($"/api/kvizovi/{kvizId}/rezultat"));
        Assert.Equal(100, rezultat.GetProperty("postotak").GetInt32());

        // OBSERVER: završen kviz je automatski ažurirao statistiku (SCRUM-28)
        var statistika = await TijeloAsync(await klijent.GetAsync("/api/statistika"));
        Assert.Equal(1, statistika[0].GetProperty("brojKvizova").GetInt32());
    }

    [Fact]
    public async Task NoviKviz_BezFraza_400()
    {
        var klijent = await NoviKorisnikAsync();

        var r = await klijent.PostAsJsonAsync("/api/kvizovi", new { tip = "Abcd", jezikId = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task DrugiOdgovorNaIstoPitanje_409()
    {
        var klijent = await NoviKorisnikAsync();
        await klijent.PostAsJsonAsync("/api/fraze", new { tekst = "dog", znacenje = "pas", jezikId = 1 });
        var tijelo = await TijeloAsync(await klijent.PostAsJsonAsync("/api/kvizovi", new { tip = "Upisivanje", jezikId = 1 }));
        var kvizId = tijelo.GetProperty("id").GetInt32();
        var frazaId = tijelo.GetProperty("pitanja")[0].GetProperty("frazaId").GetInt32();

        await klijent.PostAsJsonAsync($"/api/kvizovi/{kvizId}/odgovori", new { frazaID = frazaId, odgovor = "pas" });
        var drugi = await klijent.PostAsJsonAsync($"/api/kvizovi/{kvizId}/odgovori", new { frazaID = frazaId, odgovor = "pas" });

        Assert.Equal(HttpStatusCode.Conflict, drugi.StatusCode);
    }

    [Fact]
    public async Task TudjiKvizJeNepostojeci_404()
    {
        var vlasnik = await NoviKorisnikAsync();
        var drugi = await NoviKorisnikAsync();
        await vlasnik.PostAsJsonAsync("/api/fraze", new { tekst = "dog", znacenje = "pas", jezikId = 1 });
        var kvizId = (await TijeloAsync(await vlasnik.PostAsJsonAsync("/api/kvizovi", new { tip = "FlipCard", jezikId = 1 })))
            .GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.NotFound, (await drugi.GetAsync($"/api/kvizovi/{kvizId}/rezultat")).StatusCode);
    }
}
