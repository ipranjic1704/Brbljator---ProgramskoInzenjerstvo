# SOLID – fraze

## Prije

`FrazeController` je primao zahtjev, čistio podatke, provjeravao pravila i izravno radio s `BrbljatorDbContext`.

```csharp
public class FrazeController(BrbljatorDbContext db) : ControllerBase
{
    private async Task<string?> Provjeri(Fraza fraza)
    {
        if (fraza.Tekst.Length == 0 || fraza.Znacenje.Length == 0) return "...";
        if (fraza.Tekst.Length > 300 /* ... */) return "...";
        var postojece = await db.Fraze.Where(/* ... */).ToListAsync();
        // ...
    }
}
```

## Poslije

| Klasa | Odgovornost |
|---|---|
| `FrazeController` | HTTP zahtjev i odgovor |
| `FrazaServis` | priprema fraze i redoslijed koraka |
| `ValidatorFraze` | pokretanje pravila |
| `PraviloFraze` i izvedene klase | po jedno pravilo |
| `FrazaRepozitorij`, `JezikRepozitorij` | pristup bazi |

Sve datoteke su u `Brbljator/Services/Fraze/`.

## S – Single Responsibility

**Problem:** kontroler se morao mijenjati i zbog promjene API-ja, i zbog novog pravila, i zbog promjene baze.
**Rješenje:** svaka klasa iz tablice ima jedan razlog za promjenu.

## O – Open/Closed

**Problem:** svako novo pravilo značilo je mijenjanje metode `Provjeri`.
**Rješenje:** `ValidatorFraze` prima `IEnumerable<PraviloFraze>`. Novo pravilo dodaje se bez izmjene validatora:

```csharp
public class PraviloBezSamihBrojeva : PraviloFraze { /* ... */ }
services.AddScoped<PraviloFraze, PraviloBezSamihBrojeva>();
```

## L – Liskov Substitution

Sve izvedene klase od `PraviloFraze` poštuju isti ugovor: vraćaju `null` ili poruku, ne mijenjaju frazu, ne bacaju iznimku zbog neispravnog unosa i ne ovise o drugim pravilima. Validator ih zato koristi bez provjere konkretnog tipa. Redoslijed utječe samo na to koja se greška prva prikaže.

## I – Interface Segregation

`IFrazaCitanje` i `IFrazaPisanje` su odvojeni. `PraviloBezDuplikata` samo čita, pa nema pristup spremanju. `IJezikCitanje` sadrži samo ono što treba za jezike.

## D – Dependency Inversion

**Problem:** kontroler je ovisio izravno o `BrbljatorDbContext`.
**Rješenje:** kontroler ovisi o `IFrazaServis`, servis o sučeljima, a konkretne klase povezuju se u `FrazeRegistracija.AddFraze()`.

## Prednosti

- Pravila bez baze (`PraviloObaveznaPolja`, `PraviloDuljina`) mogu se testirati samostalno, a ostala s lažnim repozitorijem.
- Novo pravilo ne može slučajno pokvariti postojeća.
- Baza se može zamijeniti bez izmjene servisa i kontrolera.

## Cijena

Više datoteka i neizravnosti. Za aplikaciju ove veličine to se isplati tek ako se pravila i pristup podacima nastave mijenjati.
