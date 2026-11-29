namespace Brbljator.Models;

// Usporedba odgovora (partial: nastavak klase Kviz)
public partial class Kviz
{
    // Zanemaruje velika/mala slova, višestruke razmake i interpunkciju na kraju.
    // Dijakritički znakovi se razlikuju (č nije isto što i c).
    public static string Normaliziraj(string tekst) =>
        string.Join(' ', tekst.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .TrimEnd('.', '!', '?', ',', ';', ' ')
            .ToLowerInvariant();
}
