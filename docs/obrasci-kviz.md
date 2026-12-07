# Oblikovni obrasci – kviz (Toni Blažević)

| Kategorija | Obrazac | Klasa | Jira |
|---|---|---|---|
| Kreacijski | Factory Method | `SastavljacKviza` i podklase po tipu kviza | SCRUM-23, SCRUM-60 |
| Strukturni | Facade | `KvizFasada` | SCRUM-23 – SCRUM-25 |
| Ponašajni | Strategy | `IOdabirPitanja`, `NasumicanOdabir`, `OdabirPoGreskama` | SCRUM-24 |

Sve datoteke su u `Brbljator/Services/Kvizovi/`.

---

## Prije
`KvizoviController` je imao ~200 linija i radio sve sam: upite na bazu, nasumičan odabir fraza, slaganje pitanja za svaki tip kviza, provjeru odgovora, transakciju i pozivanje reakcija na završen kviz. Logika po tipu kviza bila je razbacana na četiri mjesta:

```csharp
var greska = tip switch
{
    TipKviza.Abcd when znacenja.Length < BrojOpcija => "...",
    TipKviza.Povezivanje when znacenja.Length < 2 => "...",
    _ => null
};
// ...
znacenje = tip == TipKviza.FlipCard ? f.Znacenje : null,
opcije = tip == TipKviza.Abcd ? Opcije(f, fraze, znacenja) : null
// ...
var ponudjeni = tip == TipKviza.Povezivanje ? Promijesaj(...) : null;
```

---

## 1. Factory Method – `SastavljacKviza`

Datoteka: `SastavljacKviza.cs`

### Problem
Novi tip kviza (npr. „slušanje") značio bi izmjenu na sva četiri mjesta iznad. Lako je jedno zaboraviti.

### Rješenje
```
SastavljacKviza                 (creator)
  + Sastavi(...)                zajednički tijek – isti za sve tipove
  # KreirajPitanje(...)         FACTORY METHOD – apstraktna
├── FlipCardSastavljac          pitanje sa značenjem (korisnik sam procjenjuje)
├── AbcdSastavljac              pitanje s 4 ponuđena odgovora
├── UpisivanjeSastavljac        samo tekst fraze
└── PovezivanjeSastavljac       samo tekst + izmiješani prijevodi
```

```csharp
public SastavljeniKviz Sastavi(List<Fraza> sve, IEnumerable<Fraza> poredane, int? trazeniBroj)
{
    // ... provjere, broj pitanja, bez duplikata ...
    var pitanja = odabrane.Select(f => KreirajPitanje(f, sve, znacenja)).ToList();
}

protected abstract PitanjeKviza KreirajPitanje(Fraza fraza, List<Fraza> sve, string[] znacenja);
```

Nadklasa zna **kada** joj treba pitanje, a podklasa odlučuje **kakvo** pitanje nastaje – definicija Factory Methoda sa slajda 9. Svaka podklasa uz to kaže koliko različitih prijevoda treba (`TrebaPrijevoda`) i što reći ako ih nema dovoljno.

Novi tip kviza = nova podklasa + jedna linija u `KvizoviRegistracija`. Postojeći sastavljači i fasada se ne diraju (O iz SOLID-a).

### Zašto baš Factory Method
Slajd 9 upozorava: „ako samo biraš objekt prema parametru, dovoljan je switch". Ovdje to nije slučaj: podklase ne biraju samo objekt, nego **same znaju kako ga napraviti** (ABCD bira netočne odgovore tako da se drugi prijevodi iste fraze ne ponude kao netočni; povezivanje ima dodatnu listu prijevoda). Zajednički tijek (bez duplikata, broj pitanja, provjera minimuma) je na jednom mjestu.

Razlika od Buildera (slajd 36): Factory Method odlučuje **koji** objekt nastaje, Builder **kako** se jedan složen objekt sastavlja korak po korak.

Napomena: `Sastavi()` poziva factory method kao jedan svoj korak. To je normalno – na slajdu 10 i `Obavjestavac.Obavijesti()` poziva `KreirajKanal()`. Bit Factory Methoda je u tome tko odlučuje koji objekt nastaje.

### Cijena
Pet klasa umjesto jednog `switch`a. Isplati se jer se svaki tip razlikuje u više stvari, a ne samo u jednom polju.

---

## 2. Strategy – `IOdabirPitanja`

Datoteka: `OdabirPitanja.cs`

### Problem
Fraze za kviz birale su se samo nasumično, a SCRUM-24 kaže da korisnik želi „učiti na greškama". Dodavanje `if (nacin == ...)` u kod koji sastavlja kviz raslo bi sa svakim novim načinom odabira.

### Rješenje
```csharp
public interface IOdabirPitanja
{
    NacinOdabira Nacin { get; }
    Task<IEnumerable<Fraza>> PoredajAsync(int userId, int jezikId, List<Fraza> fraze);
}
```

| Strategija | Što radi |
|---|---|
| `NasumicanOdabir` | izmiješa fraze (dosadašnje ponašanje) |
| `OdabirPoGreskama` | prvo fraze s najviše netočnih odgovora iz tablice `KvizFraza`; one s istim brojem grešaka nasumično |

Korisnik bira način u `kviz.html` („Odabir pitanja"), fasada uzme odgovarajuću strategiju:

```csharp
var poredane = await odabiri.Single(o => o.Nacin == nacin).PoredajAsync(userId, jezikId, fraze);
```

Strategija samo **poreda** fraze; koliko ih se uzme i kakva pitanja nastanu, odlučuje sastavljač. Zato se strategije i tipovi kviza slobodno kombiniraju (8 kombinacija bez ijedne dodatne klase).

### Zašto baš Strategy
- Obitelj zamjenjivih algoritama s istim ciljem („koje fraze prve?"), a izbor je u runtimeu – kao Google Maps sa slajda 29.
- Novi način (npr. „najdulje neponovljene") = nova klasa + jedna registracija; fasada i sastavljači se ne mijenjaju.
- `OdabirPoGreskama` ima vlastitu ovisnost (`IKvizPodaci`), pa je klasa bolja od obične lambde (slajd 31).

Razlika od Template Methoda (slajd 36): Strategy mijenja **cijeli algoritam** odabira kompozicijom; Template Method bi fiksirao kostur nasljeđivanjem.

---

## 3. Facade – `KvizFasada`

Datoteka: `KvizFasada.cs`

### Problem
Kontroler je morao znati redoslijed rada pet podsustava i sam otvarati transakciju. Svaka promjena u kvizu značila je diranje kontrolera.

### Rješenje
```
KvizoviController  →  KvizFasada
                        NoviAsync      ┐
                        OdgovoriAsync  ├─ orkestrira:
                        RezultatAsync  ┘
                          IKvizPodaci              (baza)
                          IOdabirPitanja           (Strategy)
                          SastavljacKviza          (Factory Method)
                          ProvjeraOdgovora         (provjera odgovora)
                          IReakcijaNaZavrsenKviz   (Observer – Ivanov dio)
```

Kontroler sada zna samo za fasadu i bavi se samo HTTP-om:

```csharp
public async Task<IActionResult> Novi(NoviKvizZahtjev zahtjev)
{
    var rezultat = await fasada.NoviAsync(MojId, zahtjev);
    return rezultat.Kviz is { } kviz ? StatusCode(201, kviz) : BadRequest(new { poruka = rezultat.Greska });
}
```

Fasada je obična klasa u DI spremniku (`services.AddScoped<KvizFasada>()`), kao `NarudzbaFasada` na slajdu 24.

### Zašto baš Facade
- Jedna jednostavna ulazna točka u složen podsustav – konobar sa slajda 22.
- Fasada **samo orkestrira**: pravi posao i dalje rade podsustavi, koji ostaju dostupni sami za sebe (npr. `ProvjeraOdgovora`).

Razlika od Adaptera i Decoratora (slajd 35): Facade daje **novo, jednostavnije** sučelje za **cijeli podsustav**; Adapter prevodi jedan objekt, Decorator dodaje ponašanje jednom objektu istog tipa.

### Cijena
Fasada ne smije postati „god object". Zato u njoj nema pravila kviza – samo redoslijed poziva. Pravila su u sastavljačima, strategijama i provjerama.

---

## Ostalo u ovom dijelu
- **SCRUM-25 (rezultat na kraju kviza)**: nedostajao je ekran rezultata. Dodan je `GET /api/kvizovi/{id}/rezultat` i prikaz u `kviz.html`: broj točnih, postotak (SCRUM-65) i tablica pitanja s vašim i točnim odgovorom.
- Granice (zadani i najveći broj pitanja, broj opcija u ABCD-u) čitaju se iz Ivanovog Singletona `PostavkeBrbljatora`.
- Reakcije na završen kviz (statistika, niz učenja) i dalje se pozivaju u istoj transakciji kao zadnji odgovor; to je sada u `KvizFasada.OdgovoriAsync`, a ne u kontroleru.
