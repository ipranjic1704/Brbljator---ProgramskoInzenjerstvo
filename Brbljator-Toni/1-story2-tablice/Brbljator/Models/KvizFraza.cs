using System.ComponentModel.DataAnnotations;

namespace Brbljator.Models;

// Tablica KvizFraza – jedno pitanje u kvizu i odgovor na njega
public class KvizFraza
{
    // Primarni ključ je par (KvizID, FrazaID), postavljen u DbContextu
    public int KvizID { get; set; }
    public Kviz Kviz { get; set; } = null!;

    public int FrazaID { get; set; }
    public Fraza Fraza { get; set; } = null!;

    public int RedniBroj { get; set; }

    [MaxLength(300)]
    public string? Odgovor { get; set; }    // kod FlipCarda ostaje prazno

    public bool? Tocno { get; set; }        // null = još nije odgovoreno
}
