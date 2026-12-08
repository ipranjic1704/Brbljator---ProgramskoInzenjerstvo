using Brbljator.Models;
using Microsoft.AspNetCore.Identity;

namespace Brbljator.Services.Prijava;

// ADAPTER (strukturni obrazac)
// Problem: PasswordHasher<TUser> je Microsoftov API koji ne smijemo mijenjati, a ima drukčije sučelje
// od onoga što našem kodu treba:
//   - svaka metoda traži objekt korisnika (zadana implementacija ga uopće ne koristi)
//   - provjera vraća enum s tri stanja (Failed, Success, SuccessRehashNeeded), a nama treba da/ne
// Rješenje: adapter implementira NAŠE sučelje IHashLozinke i prevodi pozive na TUĐI PasswordHasher.
// Ostatak aplikacije ne zna da PasswordHasher postoji. Prelazak na npr. BCrypt = novi adapter
// i jedna linija u PrijavaRegistracija, bez izmjene prijave, registracije ili profila.
public class PasswordHasherAdapter : IHashLozinke
{
    private readonly PasswordHasher<Korisnik> hasher = new();

    // PasswordHasher traži korisnika samo zbog potpisa metode; šaljemo prazan objekt
    private static readonly Korisnik BezKorisnika = new();

    public string Hash(string lozinka) =>
        hasher.HashPassword(BezKorisnika, lozinka);

    // SuccessRehashNeeded znači da je lozinka točna, ali hashirana starijim algoritmom
    public bool Odgovara(string hash, string lozinka) =>
        hasher.VerifyHashedPassword(BezKorisnika, hash, lozinka) != PasswordVerificationResult.Failed;
}
