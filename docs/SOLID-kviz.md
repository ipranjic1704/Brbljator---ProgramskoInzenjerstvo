# SOLID – kviz

## Prije

`KvizoviController` je radio sve: primao zahtjev, čitao bazu, birao pitanja, slagao opcije, ocjenjivao i spremao. Razlike među vrstama kviza bile su rasute po `switch` i `if` provjerama:

```csharp
var greska = tip switch
{
    TipKviza.Abcd when znacenja.Length < 4 => "...",
    TipKviza.Povezivanje when znacenja.Length < 2 => "...",
    _ => null
};
// ...
znacenje = tip == TipKviza.FlipCard ? f.Znacenje : null,
opcije = tip == TipKviza.Abcd ? Opcije(f, fraze, znacenja) : null
// ...
if (kviz.Tip == TipKviza.FlipCard) { /* ... */ } else { /* ... */ }
```

## Poslije

| Klasa | Odgovornost |
|---|---|
| `KvizoviController` | HTTP zahtjev i odgovor |
| `StvaranjeKviza` | odabir pitanja i stvaranje kviza |
| `OdgovaranjeNaKviz` | ocjenjivanje i bilježenje odgovora |
| `VrstaKviza` i izvedene klase | pravila pojedine vrste |
| `FrazeZaKviz`, `KvizRepozitorij` | pristup bazi |

Sve datoteke su u `Brbljator/Services/Kvizovi/`.

## S – Single Responsibility

**Problem:** kontroler se mijenjao zbog API-ja, baze i pravila svake vrste kviza.
**Rješenje:** svaka klasa iz tablice ima jedan razlog za promjenu.

## O – Open/Closed

**Problem:** nova vrsta kviza tražila je izmjene na više mjesta u kontroleru.
**Rješenje:** nova vrsta je nova klasa izvedena iz `VrstaKviza` i jedna registracija. Servisi se ne mijenjaju. Ipak, treba dodati vrijednost u `TipKviza` i prikaz u `kviz.html`.

## L – Liskov Substitution

`FlipCardKviz`, `AbcdKviz`, `UpisivanjeKviz` i `PovezivanjeKviz` mogu stajati svugdje gdje se očekuje `VrstaKviza`. Servisi nikad ne provjeravaju konkretan tip. `KvizSTekstualnimOdgovorom` sadrži zajedničko ocjenjivanje za tri vrste.

## I – Interface Segregation

Kviz ima vlastito sučelje `IFrazeZaKviz` s jednom metodom, umjesto ovisnosti o svemu što postoji za fraze. `IStvaranjeKviza` i `IOdgovaranjeNaKviz` su odvojeni.

## D – Dependency Inversion

**Problem:** kontroler je ovisio izravno o `BrbljatorDbContext`.
**Rješenje:** kontroler i servisi ovise o sučeljima, a konkretne klase povezuju se u `KvizoviRegistracija.AddKvizovi()`.

## Prednosti

- Svaka vrsta kviza može se testirati bez baze i bez HTTP-a.
- Izmjena ABCD-a ne može slučajno pokvariti ostale vrste.

## Cijena

Više datoteka i neizravnosti nego u jednom kontroleru.
