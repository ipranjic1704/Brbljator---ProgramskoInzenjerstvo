namespace Brbljator.Models;

// SCRUM-30: tablica Statistika – jedan redak po korisniku i jeziku
public class Statistika
{
    // Primarni ključ je par (UserID, JezikID), postavljen u DbContextu
    public int UserID { get; set; }
    public Korisnik Korisnik { get; set; } = null!;

    public int JezikID { get; set; }
    public Jezik Jezik { get; set; } = null!;

    public int BrojKvizova { get; set; }
    public int BrojPitanja { get; set; }
    public int BrojTocnih { get; set; }

    public DateTime ZadnjiKviz { get; set; }
}
