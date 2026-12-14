using System.Net.Http.Json;
using System.Text.Json;
using Brbljator.Services.Prijava;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Brbljator.Tests.Integracija.Api;

// Pokreće CIJELU aplikaciju (Program.cs, kolačići, kontroleri, DI) s privremenom datotekom baze.
// Nema mockova: ono što klijent šalje ide kroz pravi HTTP, pravu autentifikaciju i pravu bazu.
public class AplikacijaFabrika : WebApplicationFactory<Program>
{
    private readonly string putanja = Path.Combine(Path.GetTempPath(), $"brbljator-api-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Brbljator", $"Data Source={putanja};Pooling=False");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        try { File.Delete(putanja); } catch (IOException) { }
    }
}

// Zajednički pomoćnici za API testove. Svaki HttpClient ima svoj spremnik kolačića,
// pa je svaka prijava odvojena (kao dva preglednika).
public abstract class ApiTestBaza(AplikacijaFabrika fabrika) : IClassFixture<AplikacijaFabrika>
{
    protected HttpClient Anonimni() => fabrika.CreateClient();

    protected static string NovoIme() => "u" + Guid.NewGuid().ToString("N")[..12];

    // Registrira novog korisnika (registracija ga odmah prijavi) i vraća klijent s kolačićem
    protected async Task<HttpClient> NoviKorisnikAsync(string? ime = null)
    {
        ime ??= NovoIme();
        var klijent = Anonimni();
        var r = await klijent.PostAsJsonAsync("/api/auth/registracija",
            new { korisnickoIme = ime, email = $"{ime}@mail.hr", lozinka = "tajna123" });
        r.EnsureSuccessStatusCode();
        return klijent;
    }

    protected async Task<HttpClient> PrijavljenAsync(string ime, string lozinka)
    {
        var klijent = Anonimni();
        var r = await klijent.PostAsJsonAsync("/api/auth/login", new { korisnickoIme = ime, lozinka });
        r.EnsureSuccessStatusCode();
        return klijent;
    }

    protected static async Task<JsonElement> TijeloAsync(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.Clone();
}
