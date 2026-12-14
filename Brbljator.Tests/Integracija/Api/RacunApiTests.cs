using System.Net;
using System.Net.Http.Json;
using Brbljator.Tests.Integracija.Api;

namespace Brbljator.Tests.Integracija.Api;

// INTEGRACIJSKI TESTOVI API-ja: pravi HTTP zahtjevi, prava prijava kolačićem, prava baza.
// Ovo pokriva AuthController, FrazeController, JeziciController, KvizoviController,
// ProfilController, StatistikaController i AdminController, te njihove servise i repozitorije.

public class AuthApiTests(AplikacijaFabrika f) : ApiTestBaza(f)
{
    [Fact]
    public async Task Login_UnaprijedPostavljeniAdmin_VracaIsAdminTrue()
    {
        var r = await Anonimni().PostAsJsonAsync("/api/auth/login", new { korisnickoIme = "admin", lozinka = "admin123" });

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.True((await TijeloAsync(r)).GetProperty("isAdmin").GetBoolean());
    }

    [Fact]
    public async Task Login_KrivaLozinka_401SPorukom()
    {
        var r = await Anonimni().PostAsJsonAsync("/api/auth/login", new { korisnickoIme = "admin", lozinka = "kriva123" });

        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        Assert.Equal("Pogrešno korisničko ime ili lozinka.", (await TijeloAsync(r)).GetProperty("poruka").GetString());
    }

    [Fact]
    public async Task Login_PrazanPodatak_400()
    {
        var r = await Anonimni().PostAsJsonAsync("/api/auth/login", new { korisnickoIme = "", lozinka = "" });

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Ja_BezPrijave_401()
    {
        var r = await Anonimni().GetAsync("/api/auth/ja");

        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Registracija_PaOdmahPrijava_JaVracaNovogKorisnika()
    {
        var ime = NovoIme();
        var klijent = await NoviKorisnikAsync(ime);

        var ja = await TijeloAsync(await klijent.GetAsync("/api/auth/ja"));

        Assert.Equal(ime, ja.GetProperty("korisnickoIme").GetString());
        Assert.False(ja.GetProperty("isAdmin").GetBoolean());
    }

    [Fact]
    public async Task Registracija_NeispravnaLozinka_400()
    {
        var r = await Anonimni().PostAsJsonAsync("/api/auth/registracija",
            new { korisnickoIme = NovoIme(), email = "x@mail.hr", lozinka = "samoslova" });

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Registracija_DuplioIme_400()
    {
        var ime = NovoIme();
        await NoviKorisnikAsync(ime);

        var r = await Anonimni().PostAsJsonAsync("/api/auth/registracija",
            new { korisnickoIme = ime.ToUpperInvariant(), email = "drugi" + ime + "@mail.hr", lozinka = "tajna123" });

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal("Korisničko ime je zauzeto.", (await TijeloAsync(r)).GetProperty("poruka").GetString());
    }

    [Fact]
    public async Task Logout_BrisePrijavu()
    {
        var klijent = await NoviKorisnikAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await klijent.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await klijent.GetAsync("/api/auth/ja")).StatusCode);
    }
}

public class ProfilApiTests(AplikacijaFabrika f) : ApiTestBaza(f)
{
    [Fact]
    public async Task Profil_CitanjeIPromjenaImenaVidljivaUKolacicu()
    {
        var staro = NovoIme();
        var klijent = await NoviKorisnikAsync(staro);
        var novo = NovoIme();

        var profil = await TijeloAsync(await klijent.GetAsync("/api/profil"));
        var promjena = await klijent.PutAsJsonAsync("/api/profil",
            new { korisnickoIme = novo, email = $"{novo}@mail.hr", trenutnaLozinka = "tajna123" });
        var ja = await TijeloAsync(await klijent.GetAsync("/api/auth/ja"));

        Assert.Equal(staro, profil.GetProperty("korisnickoIme").GetString());
        Assert.Equal(HttpStatusCode.NoContent, promjena.StatusCode);
        Assert.Equal(novo, ja.GetProperty("korisnickoIme").GetString());
    }

    [Fact]
    public async Task Profil_KrivaTrenutnaLozinka_400()
    {
        var klijent = await NoviKorisnikAsync();

        var r = await klijent.PutAsJsonAsync("/api/profil",
            new { korisnickoIme = NovoIme(), email = "a@mail.hr", trenutnaLozinka = "kriva123" });

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}

public class AdminApiTests(AplikacijaFabrika f) : ApiTestBaza(f)
{
    [Fact]
    public async Task Popis_ZastitaUlogom_Anonimni401_Korisnik403_Admin200()
    {
        var korisnik = await NoviKorisnikAsync();
        var admin = await PrijavljenAsync("admin", "admin123");

        Assert.Equal(HttpStatusCode.Unauthorized, (await Anonimni().GetAsync("/api/admin/korisnici")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await korisnik.GetAsync("/api/admin/korisnici")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/korisnici")).StatusCode);
    }

    [Fact]
    public async Task Blokiranje_VlastitiRacun400_NepostojeciRacun404_TudjiRacunOnemogucujePrijavu()
    {
        var zrtva = NovoIme();
        await NoviKorisnikAsync(zrtva);
        var admin = await PrijavljenAsync("admin", "admin123");
        var idZrtve = (await TijeloAsync(await admin.GetAsync("/api/admin/korisnici")))
            .EnumerateArray().Single(k => k.GetProperty("korisnickoIme").GetString() == zrtva)
            .GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/admin/korisnici/1/blokiran", true)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync("/api/admin/korisnici/999999/blokiran", true)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync($"/api/admin/korisnici/{idZrtve}/blokiran", true)).StatusCode);

        var prijava = await Anonimni().PostAsJsonAsync("/api/auth/login", new { korisnickoIme = zrtva, lozinka = "tajna123" });
        Assert.Equal(HttpStatusCode.Unauthorized, prijava.StatusCode);
    }
}
