# SOLID – kviz i statistika

Nastavak na [SOLID-fraze.md](SOLID-fraze.md).

## L – Liskov Substitution

**Prije:** `KvizoviController.Odgovori` je preko `if (kviz.Tip == TipKviza.FlipCard) ... else ...` sam provjeravao svaki tip kviza.

**Poslije:** `ProvjeraSamoprocjene` i `ProvjeraTeksta` nasljeđuju `ProvjeraOdgovora`. Kontroler odabere provjeru i pozove `Provjeri`, bez znanja o konkretnoj klasi.

Ugovor koji poštuju sve izvedene klase:

- uvijek vraćaju `RezultatProvjere`: ocjenu ili poruku o neispravnom unosu
- ne bacaju iznimku zbog neispravnog unosa
- ne mijenjaju ulazne podatke i ne spremaju u bazu

## I – Interface Segregation

| Sučelje | Koristi ga |
|---|---|
| `IStatistikaCitanje` | `StatistikaController` (SCRUM-27) |
| `IStatistikaPisanje` | `AzuriranjeStatistike` (SCRUM-28) |

Obje implementira `StatistikaRepozitorij`, ali nijedan korisnik sučelja ne ovisi o metodi koju ne treba.

## O i D

`KvizoviController` nakon zadnjeg odgovora poziva sve `IReakcijaNaZavrsenKviz`. Ne zna da statistika postoji, pa se nova radnja dodaje novom klasom i jednom registracijom.

## Transakcija

Odgovor i reakcije spremaju se zajedno. Ako ažuriranje statistike ne uspije, ne sprema se ni zadnji odgovor, pa ga korisnik može ponovno poslati.
