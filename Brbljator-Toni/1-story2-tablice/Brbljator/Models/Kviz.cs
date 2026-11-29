using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Brbljator.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TipKviza
{
    FlipCard,
    Abcd,
    Upisivanje,
    Povezivanje
}

// Tablica Kviz – jedno rješavanje kviza
public partial class Kviz
{
    [Key]
    public int KvizID { get; set; }

    public int UserID { get; set; }
    public Korisnik Korisnik { get; set; } = null!;

    public int JezikID { get; set; }
    public Jezik Jezik { get; set; } = null!;

    public TipKviza Tip { get; set; }

    public DateTime DatumPocetka { get; set; } = DateTime.UtcNow;

    public DateTime? DatumZavrsetka { get; set; }   // null dok nisu odgovorena sva pitanja

    public List<KvizFraza> Pitanja { get; set; } = new();
}
