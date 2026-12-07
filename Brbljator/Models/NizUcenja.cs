namespace Brbljator.Models;

// Tablica NizUcenja – koliko dana zaredom korisnik rješava kvizove (jedan redak po korisniku)
public class NizUcenja
{
    // Primarni ključ je UserID, postavljen u DbContextu
    public int UserID { get; set; }
    public Korisnik Korisnik { get; set; } = null!;

    public int TrenutniNiz { get; set; }
    public int NajduljiNiz { get; set; }

    public DateOnly ZadnjiDan { get; set; }
}
