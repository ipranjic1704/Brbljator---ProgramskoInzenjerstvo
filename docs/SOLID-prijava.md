# SOLID – prijava i administracija

## Prije

`AuthController.Login` tražio je korisnika u bazi, provjeravao ga i sam izdavao kolačić. Model `Korisnik` stvarao je vlastiti `PasswordHasher`:

```csharp
public partial class Korisnik
{
    private static readonly PasswordHasher<Korisnik> Hasher = new();

    public bool Login(string lozinka, out string poruka) { /* lozinka, pa blokada */ }
}
```

`AdminController` je izravno koristio `BrbljatorDbContext`.

## Poslije

| Klasa | Odgovornost |
|---|---|
| `AuthController`, `AdminController` | HTTP zahtjev i odgovor |
| `PrijavaServis` | smije li se korisnik prijaviti |
| `KolacicServis` | izdavanje i poništavanje kolačića |
| `AdminServis` | pravila administracije |
| `ProvjeraPrijave` i izvedene klase | po jedna provjera |
| `PasswordHasherAdapter` | hashiranje i usporedba lozinke (prije `HasherLozinke`, vidi [obrasci-racun.md](obrasci-racun.md)) |
| `KorisnikRepozitorij` | pristup bazi |
| `Korisnik` | samo podaci |

Sve datoteke servisa su u `Brbljator/Services/Prijava/`.

## S – Single Responsibility

**Problem:** model i kontroler miješali su podatke, sigurnost, bazu i HTTP.
**Rješenje:** svaka klasa iz tablice ima jedan razlog za promjenu.

## O – Open/Closed

**Problem:** nova provjera prijave tražila je mijenjanje `Korisnik.Login`.
**Rješenje:** nova provjera je nova klasa izvedena iz `ProvjeraPrijave` i jedna registracija.

## L – Liskov Substitution

Sve provjere vraćaju `null` ili poruku, ne mijenjaju korisnika i ne bacaju iznimku, pa ih servis koristi bez provjere tipa. Redoslijed je ipak bitan zbog sigurnosti: poruka o blokadi smije se prikazati tek nakon točne lozinke.

## I – Interface Segregation

`ICitanjeZaPrijavu` i `IAdministracijaKorisnika` su odvojeni. Prijava ne može blokirati korisnike.

## D – Dependency Inversion

**Problem:** kontroleri su ovisili o `BrbljatorDbContext`, a `Korisnik` o konkretnom hasheru.
**Rješenje:** ovisnosti su sučelja, a konkretne klase povezuju se u `PrijavaRegistracija.AddPrijava()`.

## Prednosti

- Prijava se može testirati s lažnim repozitorijem i hasherom, bez baze.
- Algoritam hashiranja mijenja se na jednom mjestu.

## Cijena

Više datoteka i neizravnosti.

Napomena: u fazi oblikovnih obrazaca `PocetniPodaci` više ne koriste `PasswordHasher` izravno, nego `KorisnikBuilder` i `PasswordHasherAdapter`, isto kao registracija.
