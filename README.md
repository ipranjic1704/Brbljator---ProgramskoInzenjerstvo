# Brbljator

Aplikacija za učenje jezika – ASP.NET Core Web API (.NET 8), Entity Framework Core, SQLite.

## Pokretanje
1. `git clone` repozitorija
2. Otvori `Brbljator.sln` u Visual Studiju 2022/2026 (potreban .NET 8 SDK)
3. F5 – baza `brbljator.db` kreira se automatski pri prvom pokretanju (tablice Korisnik, Jezik, Fraza, Kviz, KvizFraza, Statistika, NizUcenja + početni podaci)

Postojeća baza ne dobiva nove tablice automatski, pa je nakon izmjene modela treba kreirati ispočetka.

Bazu ispočetka: zaustavi aplikaciju, obriši `Brbljator/brbljator.db*` i pokreni ponovno.

## Testni korisnici
| Korisničko ime | Lozinka | Uloga |
|---|---|---|
| admin | admin123 | administrator |
| test | test123 | korisnik |

Novi korisnik može se registrirati na ekranu za prijavu („Registrirajte se").

## Postavke
Sekcija `Brbljator` u `appsettings.json` (čita je `PostavkeBrbljatora`):

| Ključ | Zadano | Značenje |
|---|---|---|
| `MaksDuljinaTeksta` | 300 | najviše znakova u frazi, prijevodu i odgovoru (ne više od 300) |
| `ZadaniBrojPitanja` | 10 | broj pitanja ako korisnik ne upiše drugi |
| `NajvisePitanja` | 20 | najveći broj pitanja u kvizu |
| `BrojOpcijaAbcd` | 4 | broj ponuđenih odgovora u ABCD kvizu |

## Oblikovni obrasci
Svaki član tima u svom je dijelu implementirao po jedan kreacijski, strukturni i ponašajni obrazac. Detaljno objašnjenje (problem, rješenje, zašto baš taj obrazac, cijena) je u poveznicama.

| Član | Dio | Obrazac | Klasa | Problem koji rješava |
|---|---|---|---|---|
| Ivan Pranjić | [fraze i statistika](docs/obrasci-fraze-statistika.md) | Singleton | `PostavkeBrbljatora` | ista ograničenja (300 znakova, 10/20/4) bila su zakucana na više mjesta |
| | | Decorator | `IPopisFraza`, `FilterPoJeziku`, `FilterPretrage`, `SortiranjePoJeziku` | filtriranje, pretraga i sortiranje fraza u bilo kojoj kombinaciji |
| | | Observer | `IReakcijaNaZavrsenKviz`, `AzuriranjeStatistike`, `AzuriranjeNizaUcenja` | više reakcija na završen kviz, a kviz ne zna tko reagira |
| Dino Klopić | [korisnički račun](docs/obrasci-racun.md) | Builder | `KorisnikBuilder` | korisnik nikad ne nastane s čistom lozinkom ili neispravnim podacima |
| | | Adapter | `PasswordHasherAdapter` | Microsoftov `PasswordHasher` prilagođen našem sučelju `IHashLozinke` |
| | | Template Method | `IzmjenaRacuna<T>`, `Registracija`, `UredjivanjeProfila` | isti tijek registracije i uređivanja profila bez kopiranja |
| Toni Blažević | [kviz](docs/obrasci-kviz.md) | Factory Method | `SastavljacKviza` i podklase | logika svakog tipa kviza na jednom mjestu; novi tip = nova podklasa |
| | | Facade | `KvizFasada` | kontroler zna samo za jednu klasu umjesto pet podsustava |
| | | Strategy | `IOdabirPitanja`, `NasumicanOdabir`, `OdabirPoGreskama` | zamjenjiv način odabira pitanja („uči na greškama") |

Ranije faze: SOLID refaktoriranje – [fraze](docs/SOLID-fraze.md), [prijava](docs/SOLID-prijava.md), [kviz i statistika](docs/SOLID-kviz-statistika.md).

## Rad s Gitom
Grana `feature/SCRUM-xx-opis` → Pull Request → review kolege → merge u `master`.
