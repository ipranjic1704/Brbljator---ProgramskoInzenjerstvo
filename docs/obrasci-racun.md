# Oblikovni obrasci – korisnički račun (Dino Klopić)

| Kategorija | Obrazac | Klasa | Jira |
|---|---|---|---|
| Kreacijski | Builder | `KorisnikBuilder` | SCRUM-13, SCRUM-37 |
| Strukturni | Adapter | `PasswordHasherAdapter` (sučelje `IHashLozinke`) | SCRUM-37, SCRUM-40 |
| Ponašajni | Template Method | `IzmjenaRacuna<T>`, `Registracija`, `UredjivanjeProfila` | SCRUM-13, SCRUM-15 |

Sve datoteke su u `Brbljator/Services/Prijava/`.

---

## 1. Builder – `KorisnikBuilder`

Datoteka: `KorisnikBuilder.cs`

### Problem
Korisnik se stvarao u dva koraka (`PocetniPodaci.cs` prije):

```csharp
var admin = new Korisnik { KorisnickoIme = "admin", Email = "admin@brbljator.test", IsAdmin = true };
admin.LozinkaHash = hasher.HashPassword(admin, "admin123");
```

- Ako netko zaboravi drugi redak ili napiše `LozinkaHash = "admin123"`, u bazu ide **čista lozinka**.
- Ništa ne provjerava je li ime ispravno ili e-mail u ispravnom obliku.
- Registracija (SCRUM-13) bi istu ceremoniju ponovila na trećem mjestu.

### Rješenje
```csharp
var korisnik = new KorisnikBuilder(hash)
    .KorisnickoIme("ana")
    .Email("Ana@Mail.hr")      // spremi se kao ana@mail.hr
    .Lozinka("tajna123")       // čista lozinka živi samo u builderu
    .Build();                  // provjeri sva pravila i hashira lozinku
```

| Dio | Zašto |
|---|---|
| metode vraćaju `this` | pozivi se ulančavaju, čitljivo i bilo kojim redom |
| `KaoAdmin()` | opcionalni korak – tko ga ne treba, ne poziva ga |
| `Build()` | provjeri ime, e-mail i lozinku (`PravilaRacuna`) i **uvijek** hashira lozinku |
| iznimka u `Build()` | neispravan korisnik nikad ne nastane; pogrešan unos korisnika hvata se ranije, u `Validiraj` |

Koriste ga `Registracija` i `PocetniPodaci` – sada oba stvaraju korisnika istim putem.

### Zašto baš Builder
Slajd 14 kaže da u C#-u Builder često ne treba jer postoji object initializer s `required` i `init`. Ali kaže i kada ipak treba: kad postoje **pravila i koraci između polja**. Ovdje lozinka mora proći kroz hasher prije nego postane `LozinkaHash`, a ime i e-mail se normaliziraju i provjeravaju. Object initializer to ne može zajamčiti.

Razlika od Factory Methoda (slajd 36): Factory Method odlučuje **koji** objekt nastaje, Builder odlučuje **kako** se složen objekt sastavlja, korak po korak.

### Cijena
Dodatna klasa. Za objekt s dva ili tri polja bez pravila bila bi višak.

---

## 2. Adapter – `PasswordHasherAdapter`

Datoteke: `PasswordHasherAdapter.cs`, sučelje `IHashLozinke` u `Sucelja.cs`

### Problem
`PasswordHasher<TUser>` je Microsoftov API koji ne smijemo mijenjati, a ima drukčije sučelje od onoga što našem kodu treba:

| Microsoftov `PasswordHasher<Korisnik>` | Što nama treba |
|---|---|
| `HashPassword(Korisnik user, string password)` | `Hash(string lozinka)` |
| `VerifyHashedPassword(Korisnik user, string hash, string password)` → `Failed` / `Success` / `SuccessRehashNeeded` | `Odgovara(string hash, string lozinka)` → `true` / `false` |

Objekt korisnika traži se samo zbog potpisa – zadana implementacija ga ne koristi. Prije se `PasswordHasher` koristio izravno na dva mjesta (`HasherLozinke` i `PocetniPodaci`), svaki put s tom ceremonijom.

### Rješenje
```csharp
// NAŠE sučelje – jedino što ostatak aplikacije poznaje
public interface IHashLozinke
{
    string Hash(string lozinka);
    bool Odgovara(string hash, string lozinka);
}

// adapter implementira naše sučelje i omata TUĐI objekt
public class PasswordHasherAdapter : IHashLozinke
{
    private readonly PasswordHasher<Korisnik> hasher = new();
    private static readonly Korisnik BezKorisnika = new();

    public string Hash(string lozinka) => hasher.HashPassword(BezKorisnika, lozinka);

    public bool Odgovara(string hash, string lozinka) =>
        hasher.VerifyHashedPassword(BezKorisnika, hash, lozinka) != PasswordVerificationResult.Failed;
}
```

Koriste ga: `ProvjeraIspravneLozinke` (prijava), `KorisnikBuilder` (registracija), `UredjivanjeProfila` (promjena lozinke) i `PocetniPodaci`.

### Zašto baš Adapter
- Imamo tuđe sučelje koje ne smijemo mijenjati i naše sučelje koje kod očekuje – točno slučaj sa slajda 16 (BrziPay).
- Adapter **samo prevodi** (enum s tri stanja → `bool`, maknut nepotreban parametar). Nema poslovne logike.
- Prelazak na npr. BCrypt = novi adapter i jedna linija u `PrijavaRegistracija`. Prijava, registracija i profil se ne diraju (D iz SOLID-a).

Razlika od Decoratora (slajd 35): Adapter **mijenja sučelje** (prevodi), Decorator ga zadržava i dodaje ponašanje.

### Promjena u odnosu na SOLID refaktoriranje
`IProvjeraLozinke` / `HasherLozinke` iz SOLID faze zamijenjeni su s `IHashLozinke` / `PasswordHasherAdapter`, jer registraciji i profilu treba i hashiranje, a ne samo provjera.

---

## 3. Template Method – `IzmjenaRacuna<TZahtjev>`

Datoteka: `IzmjenaRacuna.cs`

### Problem
Registracija (SCRUM-13) i uređivanje profila (SCRUM-15) imaju isti tijek:

1. provjeri unos
2. pripremi korisnika
3. provjeri da ime i e-mail nema netko drugi
4. spremi

Da je tijek kopiran u dvije klase, bug (npr. zaboravljena provjera e-maila) popravio bi se samo u jednoj – točno DOST-52 sa slajda 32.

### Rješenje
```csharp
public abstract class IzmjenaRacuna<TZahtjev>(IRacuni racuni)
{
    // template method – nije virtual, redoslijed je zakon
    public async Task<RezultatRacuna> IzvrsiAsync(TZahtjev zahtjev)
    {
        Validiraj(zahtjev);                    // 1. apstraktno – razlikuje se
        await PripremiAsync(zahtjev);          // 2. apstraktno – razlikuje se
        await ProvjeriJedinstvenostAsync(...); // 3. privatno – isto za sve
        await Racuni.SpremiAsync(korisnik);    // 4. isto za sve
    }
}
```

| Korak | `Registracija` | `UredjivanjeProfila` |
|---|---|---|
| `Validiraj` | ime, e-mail, lozinka | trenutna lozinka obavezna; ime, e-mail; nova lozinka samo ako je upisana |
| `PripremiAsync` | novi korisnik preko **Buildera** | učita korisnika, provjeri trenutnu lozinku, primijeni izmjene |
| jedinstvenost | zajednička | zajednička (preskače samog sebe preko `IDUser`) |
| spremanje | zajedničko | zajedničko |

Kontroleri ovise o nadklasi, a ne o konkretnoj podklasi:

```csharp
services.AddScoped<IzmjenaRacuna<RegistracijaZahtjev>, Registracija>();
services.AddScoped<IzmjenaRacuna<ProfilZahtjev>, UredjivanjeProfila>();
```

### Zašto baš Template Method
- Kostur je **fiksan** i mora biti isti za oba slučaja; mijenjaju se samo pojedini koraci.
- „Hollywood principle": nadklasa zove podklasu (`Validiraj`, `PripremiAsync`), a ne obrnuto.

Razlika od Strategyja (slajd 36): Strategy mijenja **cijeli algoritam** kompozicijom, u runtimeu. Ovdje se algoritam ne mijenja – mijenjaju se samo dva koraka, a nasljeđivanje jamči da nitko ne preskoči provjeru jedinstvenosti.

### Zašto nema hooka
Slajd 33 pokazuje i hook (virtualnu metodu s defaultom). Nismo ga dodali jer nijedna podklasa ne treba korak koji druga nema – hook „za svaki slučaj" bio bi pattern-itis (slajd 38).

### Cijena
Podklase ovise o nadklasi (nasljeđivanje). Ako bi se koraci počeli mijenjati neovisno jedan o drugome, bolji bi bio Strategy.

---

## Ostalo u ovom dijelu
- `PravilaRacuna` – pravila za ime (3–50 znakova, A–Z, brojke, `.` `_` `-`), e-mail i lozinku (6–100 znakova, barem jedno slovo i jedna brojka). Koriste ih i Builder i Template Method (SCRUM-38).
- „Ana" i „ana" smatraju se istim korisničkim imenom.
- Nakon registracije korisnik je odmah prijavljen; nakon promjene imena kolačić se osvježava.
- Ekrani: `registracija.html` (SCRUM-36), `profil.html` (SCRUM-42), linkovi na `index.html` i `pocetna.html`.
