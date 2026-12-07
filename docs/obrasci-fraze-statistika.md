# Oblikovni obrasci – fraze i statistika (Ivan Pranjić)

| Kategorija | Obrazac | Klasa | Jira |
|---|---|---|---|
| Kreacijski | Singleton | `PostavkeBrbljatora` | – |
| Strukturni | Decorator | `IPopisFraza`, `FilterFraza` i izvedene klase | SCRUM-20, SCRUM-21 |
| Ponašajni | Observer | `IReakcijaNaZavrsenKviz`, `AzuriranjeStatistike`, `AzuriranjeNizaUcenja` | SCRUM-28 |

---

## 1. Singleton – `PostavkeBrbljatora`

Datoteka: `Brbljator/Services/Postavke/PostavkeBrbljatora.cs`

### Problem
Ista ograničenja bila su zakucana na više mjesta:

```csharp
// PraviloDuljina (fraze)
private const int Najvise = 300;
// ProvjeraTeksta (odgovor u kvizu)
private const int Najvise = 300;
// KvizoviController
private const int ZadaniBrojPitanja = 10;
private const int NajvisePitanja = 20;
private const int BrojOpcija = 4;
```

Promjena jednog broja značila je traženje po cijelom kodu, a lako je bilo promijeniti ga na jednom mjestu i zaboraviti drugo (isti problem kao DOST-03 na vježbama).

### Rješenje
Jedna instanca koja jednom pročita sekciju `"Brbljator"` iz `appsettings.json`:

```csharp
public sealed class PostavkeBrbljatora
{
    private static readonly Lazy<PostavkeBrbljatora> instanca = new(() => new PostavkeBrbljatora());
    public static PostavkeBrbljatora Instance => instanca.Value;
    private PostavkeBrbljatora() { /* čitanje appsettings.json */ }
}

// bilo gdje u aplikaciji:
var najvise = PostavkeBrbljatora.Instance.MaksDuljinaTeksta;
```

| Dio | Zašto |
|---|---|
| `private` konstruktor | nitko izvan klase ne može napraviti drugu instancu |
| `sealed` | nema podklase koja bi zaobišla privatni konstruktor |
| `Lazy<T>` | objekt nastaje tek pri prvom pristupu; thread-safe bez ručnog zaključavanja |
| `Instance` svojstvo | jedna pristupna točka (C# konvencija umjesto `getInstance()`) |

Koriste ga: `PraviloDuljina`, `ProvjeraTeksta`, a u Tonijevom dijelu `SastavljacKviza` i `AbcdSastavljac`.

### Zašto baš Singleton
- Postavke su po prirodi **jedne za cijelu aplikaciju** i ne mijenjaju se dok aplikacija radi.
- Koriste ih i klase koje nastaju bez DI spremnika (npr. pravila koja čitaju granicu u statičkom svojstvu).

### Cijena (i zašto to znamo)
Singleton je skrivena ovisnost: iz potpisa klase `PraviloDuljina` ne vidi se da ovisi o postavkama, a u testu ih je teško zamijeniti. U ASP.NET Coreu bi se isto moglo napraviti s `AddSingleton<IPostavke, Postavke>()` (DI singleton). Razlika: kod DI singletona na jednu instancu pazi spremnik, a klasa ostaje obična. Ovdje smo namjerno napisali klasični GoF Singleton jer je zadatak pokazati obrazac, a postavke su samo za čitanje, pa skrivena ovisnost ne stvara probleme sa stanjem.

`[MaxLength(300)]` u modelima ostaje konstanta jer atributi u C#-u primaju samo konstante. Zato `MaksDuljinaTeksta` ne može biti veći od 300 (`Math.Clamp`).

---

## 2. Decorator – filtri popisa fraza

Datoteka: `Brbljator/Services/Fraze/FiltriFraza.cs`

### Problem
SCRUM-20 i SCRUM-21 traže da se popis fraza može filtrirati po jeziku, pretraživati i sortirati, **u bilo kojoj kombinaciji**. Dvije loše opcije:

- jedna metoda s parametrom za svaku opciju i `if` za svaki: raste sa svakom novom opcijom;
- zasebna klasa za svaku kombinaciju (`FrazePoJezikuSPretragom`...): s 3 opcije to je 8 klasa, s 5 opcija 32 (isti problem kao burger s dodacima na vježbama).

### Rješenje
```
IPopisFraza            (komponenta – zajedničko sučelje)
├── SveFraze           (osnovna komponenta – sve fraze korisnika iz baze)
└── FilterFraza        (bazni dekorator: JE IPopisFraza i IMA IPopisFraza)
    ├── FilterPoJeziku
    ├── FilterPretrage
    └── SortiranjePoJeziku
```

Svaki filtar pita unutarnji popis za fraze i doda svoj dio („delegiraj, pa dodaj"):

```csharp
public override async Task<List<FrazaPrikaz>> DohvatiAsync(int userId)
{
    var fraze = await Unutarnji.DohvatiAsync(userId);          // delegiraj
    return fraze.Where(f => f.JezikId == jezikId).ToList();    // dodaj svoje
}
```

`FrazaServis.PopisAsync` slaže filtre prema onome što je korisnik odabrao:

```csharp
IPopisFraza popis = new SveFraze(citanje);
if (upit.JezikID is { } jezikId)              popis = new FilterPoJeziku(popis, jezikId);
if (!string.IsNullOrWhiteSpace(upit.Pretraga)) popis = new FilterPretrage(popis, upit.Pretraga.Trim());
if (upit.SortiranoPoJeziku)                    popis = new SortiranjePoJeziku(popis);
```

### Zašto baš Decorator
- Svi filtri imaju **isto sučelje** kao ono što omataju, pa se mogu slagati jedan na drugi, bilo kojim redom.
- Novi filtar (npr. „samo fraze sa situacijom") = nova klasa i jedan `if` u servisu; postojeći filtri se ne diraju (O iz SOLID-a).
- Svaki filtar ima jednu odgovornost (S iz SOLID-a).

Razlika od Adaptera i Facadea (slajd 35): dekorator **ne mijenja sučelje** (Adapter ga mijenja) i omata **jedan objekt istog tipa** (Facade skriva cijeli podsustav).

### Zašto se dekoratori ne registriraju u DI
Svaki dekorator ovisi o vrijednostima iz zahtjeva (odabrani jezik, pojam za pretragu), a te vrijednosti DI spremnik ne zna. Zato ih servis slaže sam, po zahtjevu.

### Cijena
- Filtriranje je u memoriji, a ne u SQL upitu. Za broj fraza jednog korisnika to je zanemarivo, a pretraga ionako mora biti u memoriji jer SQLite ne zna izjednačiti velika i mala slova poput Č i č.
- Kod dubokog omatanja stack trace ima više razina.

### Uz Decorator: SCRUM-19 (uredi / obriši)
- `PUT /api/fraze/{id}` prolazi kroz **ista pravila** kao dodavanje (`ValidatorFraze`). `PraviloBezDuplikata` sad preskače frazu koja se uređuje (`p.Id != fraza.FrazaID`).
- `DELETE /api/fraze/{id}` frazu samo označi kao `Obrisana`, da rezultati starih kvizova ostanu točni.
- Korisnik može mijenjati samo svoje fraze; tuđa fraza vraća 404, kao da ne postoji.

---

## 3. Observer – reakcije na završen kviz

Datoteke: `Brbljator/Services/Kvizovi/IReakcijaNaZavrsenKviz.cs`, `Brbljator/Services/Statistike/AzuriranjeStatistike.cs`, `Brbljator/Services/Statistike/AzuriranjeNizaUcenja.cs`

### Problem
Kad korisnik odgovori na zadnje pitanje, treba se dogoditi više stvari: ažurirati statistiku (SCRUM-28) i niz uzastopnih dana učenja. Da kviz sam zove `statistika.Zabiljezi(...)`, pa `niz.Zabiljezi(...)`, on bi morao znati za svaki dio aplikacije koji reagira, a svaka nova reakcija značila bi izmjenu koda kviza.

### Rješenje
| Uloga | Klasa |
|---|---|
| Sučelje pretplatnika | `IReakcijaNaZavrsenKviz` |
| Pretplatnici | `AzuriranjeStatistike`, `AzuriranjeNizaUcenja` |
| Objavljivač (subject) | `KvizFasada.OdgovoriAsync` (Tonijev dio) |
| Pretplata | registracija u `StatistikaRegistracija.AddStatistika()` |

```csharp
// objavljivač ne zna tko su pretplatnici, samo da implementiraju sučelje
foreach (var reakcija in reakcije)
    await reakcija.ObradiAsync(kviz);
```

```csharp
// pretplata: nova reakcija = nova klasa + jedna linija
services.AddScoped<IReakcijaNaZavrsenKviz, AzuriranjeStatistike>();
services.AddScoped<IReakcijaNaZavrsenKviz, AzuriranjeNizaUcenja>();
```

### Zašto baš Observer
- Jedan objavljuje, više njih sluša (1 → N), a objavljivač ih ne poznaje (slajd 36: razlika od Mediatora).
- `AzuriranjeNizaUcenja` dodan je **bez ijedne izmjene u kodu kviza** – to je cijela poanta obrasca (O iz SOLID-a).

### Zašto preko DI spremnika, a ne C# `event`
C# `event` (slajd 28) pretplatnike drži na jednom objektu. Naši pretplatnici trebaju `BrbljatorDbContext`, koji živi samo jedan HTTP zahtjev (scoped). DI spremnik za svaki zahtjev napravi svježe pretplatnike s ispravnim `DbContextom`, pa nema problema sa zaboravljenom odjavom (`-=`) i curenjem memorije, na koje upozorava slajd 26.

### Cijena
- Redoslijed obavijesti nije dio ugovora – nijedan pretplatnik ne smije ovisiti o tome je li drugi već odradio svoje.
- Svi pretplatnici rade u istoj transakciji kao zadnji odgovor: ako jedan ne uspije, ne sprema se ništa i korisnik može ponovno poslati odgovor.

### Niz učenja (novi pretplatnik)
- Tablica `NizUcenja`: jedan redak po korisniku (`TrenutniNiz`, `NajduljiNiz`, `ZadnjiDan`).
- Više kvizova istog dana broji se kao jedan dan; ako je zadnji dan bio jučer, niz raste; inače kreće od 1.
- `GET /api/statistika/niz` vraća 0 za trenutni niz ako korisnik nije učio ni danas ni jučer.
- Prikaz je na `statistika.html`.

## Popravak: tablice koje nedostaju u staroj bazi

**Problem:** `EnsureCreated` stvara tablice samo kad baza ne postoji. U bazi nastaloj prije SCRUM-30 nije bilo tablice `Statistika`, pa su zadnji odgovor u kvizu i ekran Statistika padali s `no such table: Statistika`. Isto bi se dogodilo s novom tablicom `NizUcenja`.

**Rješenje:** `Data/NadopunaBaze.cs` pri pokretanju usporedi tablice iz EF modela s tablicama u `sqlite_master` i za one koje nedostaju izvede njihov dio skripte iz `GenerateCreateScript()` (tablica, indeksi, početni podaci), u jednoj transakciji. Postojeći podaci ostaju, a u log se zapiše koje su tablice dodane.

**Granica:** dodaju se cijele tablice, ne i novi stupci u postojećim tablicama – za to bi trebale EF migracije.
