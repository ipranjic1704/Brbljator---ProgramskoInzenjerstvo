using Brbljator.Data;
using Brbljator.Models;
using Brbljator.Services.Fraze;
using Brbljator.Services.Kvizovi;
using Brbljator.Services.Postavke;
using Brbljator.Services.Prijava;
using Brbljator.Services.Statistike;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Brbljator.Tests.Integracija.Servisi;

// INTEGRACIJSKI TESTOVI servisa: DI spremnik s pravim registracijama, prava baza, bez mockova.
// Ovo su testovi koji dokazuju da klase surađuju ispravno, npr. da kviz završen na zadnjem pitanju
// doista ažurira statistiku i niz učenja (OBSERVER).
public class ServisiIntegracijaTests : IDisposable
{
    private readonly SqliteConnection veza = new("Data Source=:memory:");
    private readonly ServiceProvider sp;

    public ServisiIntegracijaTests()
    {
        veza.Open();

        var services = new ServiceCollection();
        services.AddDbContext<BrbljatorDbContext>(o => o.UseSqlite(veza));
        services.AddFraze();
        services.AddKvizovi();
        services.AddStatistika();
        services.AddPrijava();
        sp = services.BuildServiceProvider();

        // Stvara tablice i početne jezike
        using var scope = sp.CreateScope();
        scope.ServiceProvider.GetRequiredService<BrbljatorDbContext>().Database.EnsureCreated();
    }

    public void Dispose()
    {
        sp.Dispose();
        veza.Dispose();
    }

    private AsyncServiceScope Scope() => sp.CreateAsyncScope();

    private async Task<int> NapraviKorisnikaAsync(string ime)
    {
        await using var scope = Scope();
        var racuni = scope.ServiceProvider.GetRequiredService<IRacuni>();
        var korisnik = new KorisnikBuilder(new PasswordHasherAdapter())
            .KorisnickoIme(ime).Email($"{ime}@mail.hr").Lozinka("tajna123").Build();
        await racuni.SpremiAsync(korisnik);
        return korisnik.IDUser;
    }

    // ---------- DI registracija ----------

    [Fact]
    public void DI_PravilaFrazeIdeRedomKakoJeRegistrirano()
    {
        using var scope = sp.CreateScope();

        var pravila = scope.ServiceProvider.GetServices<PraviloFraze>().Select(p => p.GetType()).ToList();

        Assert.Equal(
            new[] { typeof(PraviloJezikPostoji), typeof(PraviloObaveznaPolja), typeof(PraviloDuljina), typeof(PraviloBezDuplikata) },
            pravila);
    }

    [Fact]
    public void DI_SljedeceUslugeSeMoguRazrijesiti()
    {
        using var scope = sp.CreateScope();
        var p = scope.ServiceProvider;

        Assert.IsType<FrazaServis>(p.GetRequiredService<IFrazaServis>());
        Assert.IsType<KvizFasada>(p.GetRequiredService<KvizFasada>());
        Assert.IsType<Registracija>(p.GetRequiredService<IzmjenaRacuna<RegistracijaZahtjev>>());
        Assert.IsType<PasswordHasherAdapter>(p.GetRequiredService<IHashLozinke>());
        Assert.Equal(2, p.GetServices<IReakcijaNaZavrsenKviz>().Count());
        Assert.Equal(4, p.GetServices<SastavljacKviza>().Count());
    }

    // ---------- FRAZE ----------

    [Fact]
    public async Task FrazaServis_OdbijaDuplikatIliPredugDuNeSprema()
    {
        var korisnik = await NapraviKorisnikaAsync("ana");
        await using var scope = Scope();
        var servis = scope.ServiceProvider.GetRequiredService<IFrazaServis>();

        var prva = await servis.DodajAsync(korisnik, new FrazaZahtjev("dog", "pas", null, 1));
        var isto = await servis.DodajAsync(korisnik, new FrazaZahtjev("DOG", "PAS", null, 1));
        var predugo = await servis.DodajAsync(korisnik, new FrazaZahtjev(new string('a', 301), "x", null, 1));

        Assert.NotNull(prva.Id);
        Assert.Equal("Već imate ovu frazu s istim značenjem.", isto.Greska);
        Assert.Equal("Svako polje smije imati najviše 300 znakova.", predugo.Greska);
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<BrbljatorDbContext>().Fraze.CountAsync());
    }

    [Fact]
    public async Task FrazaServis_UredivanjeSamogSebeNijeDuplikat()
    {
        var korisnik = await NapraviKorisnikaAsync("ana");
        await using var scope = Scope();
        var servis = scope.ServiceProvider.GetRequiredService<IFrazaServis>();
        var id = (await servis.DodajAsync(korisnik, new FrazaZahtjev("dog", "pas", null, 1))).Id!.Value;

        var rezultat = await servis.UrediAsync(korisnik, id, new FrazaZahtjev("dog", "pas", "u parku", 1));

        Assert.Equal(StatusIzmjene.Uspjeh, rezultat.Status);
        Assert.Equal("u parku", (await scope.ServiceProvider.GetRequiredService<BrbljatorDbContext>().Fraze.FindAsync(id))!.Situacija);
    }

    [Fact]
    public async Task FrazaServis_BrisanjeJeMekoIPopisGaNePrikazuje()
    {
        var korisnik = await NapraviKorisnikaAsync("ana");
        await using var scope = Scope();
        var servis = scope.ServiceProvider.GetRequiredService<IFrazaServis>();
        var id = (await servis.DodajAsync(korisnik, new FrazaZahtjev("dog", "pas", null, 1))).Id!.Value;

        Assert.True(await servis.ObrisiAsync(korisnik, id));

        Assert.Empty(await servis.PopisAsync(korisnik, new UpitFraza(null, null, false)));
        Assert.True((await scope.ServiceProvider.GetRequiredService<BrbljatorDbContext>().Fraze.FindAsync(id))!.Obrisana);
    }

    [Fact]
    public async Task FrazaServis_PopisSaFilterimaNadBazom()
    {
        var korisnik = await NapraviKorisnikaAsync("ana");
        await using var scope = Scope();
        var servis = scope.ServiceProvider.GetRequiredService<IFrazaServis>();
        await servis.DodajAsync(korisnik, new FrazaZahtjev("Dog", "pas", null, 1));
        await servis.DodajAsync(korisnik, new FrazaZahtjev("Hund", "pas", null, 2));
        await servis.DodajAsync(korisnik, new FrazaZahtjev("cat", "mačka", null, 1));

        var engleski = await servis.PopisAsync(korisnik, new UpitFraza(1, null, true));
        var pretraga = await servis.PopisAsync(korisnik, new UpitFraza(null, "PAS", false));

        Assert.Equal(new[] { "cat", "Dog" }, engleski.Select(f => f.Tekst).ToArray());
        Assert.Equal(2, pretraga.Count);
    }

    // ---------- KVIZOVI + STATISTIKA (OBSERVER kroz cijeli tok) ----------

    [Fact]
    public async Task Kviz_ZavrsetakNaZadnjemPitanju_AzuriraStatistikuINizUcenja()
    {
        var korisnik = await NapraviKorisnikaAsync("ana");
        await using var scope = Scope();
        var p = scope.ServiceProvider;
        var servis = p.GetRequiredService<IFrazaServis>();
        await servis.DodajAsync(korisnik, new FrazaZahtjev("dog", "pas", null, 1));
        await servis.DodajAsync(korisnik, new FrazaZahtjev("cat", "mačka", null, 1));
        var fasada = p.GetRequiredService<KvizFasada>();

        var db = p.GetRequiredService<BrbljatorDbContext>();
        var novi = await fasada.NoviAsync(korisnik, new NoviKvizZahtjev(TipKviza.Upisivanje, 1, 2, NacinOdabira.Nasumicno));
        var pitanja = novi.Kviz!.Pitanja;

        // Prvo pitanje netočno, drugo točno (točan prijevod čitamo iz baze)
        var prvi = await fasada.OdgovoriAsync(korisnik, novi.Kviz.Id, new OdgovorZahtjev(pitanja[0].FrazaId, "netočno", null));
        var tocnoZaDrugo = (await db.Fraze.FindAsync(pitanja[1].FrazaId))!.Znacenje;
        var drugi = await fasada.OdgovoriAsync(korisnik, novi.Kviz.Id, new OdgovorZahtjev(pitanja[1].FrazaId, tocnoZaDrugo, null));

        Assert.False(prvi.Zavrsen);
        Assert.True(drugi.Zavrsen);

        var statistika = await db.Statistike.SingleAsync(s => s.UserID == korisnik);
        Assert.Equal(1, statistika.BrojKvizova);
        Assert.Equal(2, statistika.BrojPitanja);
        var niz = await db.NizoviUcenja.SingleAsync(n => n.UserID == korisnik);
        Assert.Equal(1, niz.TrenutniNiz);
    }

    [Fact]
    public async Task Kviz_RezultatPokazujePostotakTocnih()
    {
        var korisnik = await NapraviKorisnikaAsync("ana");
        await using var scope = Scope();
        var p = scope.ServiceProvider;
        await p.GetRequiredService<IFrazaServis>().DodajAsync(korisnik, new FrazaZahtjev("dog", "pas", null, 1));
        var fasada = p.GetRequiredService<KvizFasada>();
        var novi = await fasada.NoviAsync(korisnik, new NoviKvizZahtjev(TipKviza.FlipCard, 1, 1, null));
        await fasada.OdgovoriAsync(korisnik, novi.Kviz!.Id, new OdgovorZahtjev(novi.Kviz.Pitanja[0].FrazaId, null, true));

        var rezultat = await fasada.RezultatAsync(korisnik, novi.Kviz.Id);

        Assert.Equal(100, rezultat!.Postotak);
        Assert.True(rezultat.Zavrsen);
    }

    [Fact]
    public async Task Kviz_TudjiKvizNijeVidljiv()
    {
        var ana = await NapraviKorisnikaAsync("ana");
        var ivan = await NapraviKorisnikaAsync("ivan");
        await using var scope = Scope();
        var p = scope.ServiceProvider;
        await p.GetRequiredService<IFrazaServis>().DodajAsync(ana, new FrazaZahtjev("dog", "pas", null, 1));
        var fasada = p.GetRequiredService<KvizFasada>();
        var novi = await fasada.NoviAsync(ana, new NoviKvizZahtjev(TipKviza.FlipCard, 1, 1, null));

        Assert.Null(await fasada.RezultatAsync(ivan, novi.Kviz!.Id));
    }

    [Fact]
    public async Task PoGreskama_PrvoIdeFrazaNaKojuJeKorisnikGriješio()
    {
        var korisnik = await NapraviKorisnikaAsync("ana");
        await using var scope = Scope();
        var p = scope.ServiceProvider;
        var servis = p.GetRequiredService<IFrazaServis>();
        var dog = (await servis.DodajAsync(korisnik, new FrazaZahtjev("dog", "pas", null, 1))).Id!.Value;
        var fasada = p.GetRequiredService<KvizFasada>();

        // Prvi kviz ima samo jednu frazu ("dog"), pa nasumični odabir ne može izabrati drugu.
        // Bez toga test bi slučajno prolazio samo kad bi kviz izabrao "dog".
        var prvi = await fasada.NoviAsync(korisnik, new NoviKvizZahtjev(TipKviza.Upisivanje, 1, 1, NacinOdabira.Nasumicno));
        await fasada.OdgovoriAsync(korisnik, prvi.Kviz!.Id, new OdgovorZahtjev(dog, "krivo", null));

        // Tek sada dodajemo drugu frazu; ona nema greške pa mora ići iza "dog"
        await servis.DodajAsync(korisnik, new FrazaZahtjev("cat", "mačka", null, 1));

        var drugi = await fasada.NoviAsync(korisnik, new NoviKvizZahtjev(TipKviza.Upisivanje, 1, 1, NacinOdabira.PoGreskama));

        Assert.Equal(dog, drugi.Kviz!.Pitanja[0].FrazaId);
    }

    // ---------- PRIJAVA ----------

    [Fact]
    public async Task Registracija_PaPrijava_RadiStvarnoNadBazom()
    {
        await using var scope = Scope();
        var p = scope.ServiceProvider;

        var reg = await p.GetRequiredService<IzmjenaRacuna<RegistracijaZahtjev>>()
            .IzvrsiAsync(new RegistracijaZahtjev("ana", "ANA@mail.hr", "tajna123"));
        var prijava = await p.GetRequiredService<IPrijavaServis>().PrijaviAsync("ana", "tajna123");
        var kriva = await p.GetRequiredService<IPrijavaServis>().PrijaviAsync("ana", "kriva123");

        Assert.Null(reg.Greska);
        Assert.Equal("ana@mail.hr", reg.Korisnik!.Email);            // e-mail se sprema malim slovima
        Assert.NotEqual("tajna123", reg.Korisnik.LozinkaHash);       // lozinka je hashirana
        Assert.NotNull(prijava.Korisnik);
        Assert.Equal(ProvjeraPrijave.PorukaPogresnaPrijava, kriva.Poruka);
    }

    [Fact]
    public async Task Registracija_ZauzetoImeJeOdbijenoBezObziraNaVelikaSlova()
    {
        await NapraviKorisnikaAsync("ana");
        await using var scope = Scope();

        var rezultat = await scope.ServiceProvider.GetRequiredService<IzmjenaRacuna<RegistracijaZahtjev>>()
            .IzvrsiAsync(new RegistracijaZahtjev("ANA", "drugi@mail.hr", "tajna123"));

        Assert.Equal("Korisničko ime je zauzeto.", rezultat.Greska);
    }

    [Fact]
    public async Task Admin_BlokiranjeOnemogucujePrijavu()
    {
        var admin = await NapraviKorisnikaAsync("admin");
        var zrtva = await NapraviKorisnikaAsync("zrtva");
        await using var scope = Scope();
        var p = scope.ServiceProvider;

        Assert.Equal(RezultatBlokiranja.VlastitiRacun, await p.GetRequiredService<IAdminServis>().PostaviBlokiranAsync(admin, admin, true));
        Assert.Equal(RezultatBlokiranja.Uspjeh, await p.GetRequiredService<IAdminServis>().PostaviBlokiranAsync(admin, zrtva, true));

        var rezultat = await p.GetRequiredService<IPrijavaServis>().PrijaviAsync("zrtva", "tajna123");

        Assert.Equal("Vaš račun je blokiran. Obratite se administratoru.", rezultat.Poruka);
    }

    [Fact]
    public async Task Profil_PromjenaImenaTrazeTrenutnuLozinku()
    {
        var korisnik = await NapraviKorisnikaAsync("ana");
        await using var scope = Scope();
        var uredjivanje = scope.ServiceProvider.GetRequiredService<IzmjenaRacuna<ProfilZahtjev>>();

        var kriva = await uredjivanje.IzvrsiAsync(new ProfilZahtjev(korisnik, new ProfilUnos("novo", "ana@mail.hr", "kriva123", null)));
        var ispravna = await uredjivanje.IzvrsiAsync(new ProfilZahtjev(korisnik, new ProfilUnos("novo", "ana@mail.hr", "tajna123", null)));

        Assert.Equal("Trenutna lozinka nije točna.", kriva.Greska);
        Assert.Equal("novo", ispravna.Korisnik!.KorisnickoIme);
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<BrbljatorDbContext>().Korisnici.CountAsync(k => k.KorisnickoIme == "novo"));
    }
}
