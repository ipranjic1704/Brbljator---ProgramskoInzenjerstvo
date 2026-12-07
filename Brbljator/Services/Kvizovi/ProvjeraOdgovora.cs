using Brbljator.Models;
using Brbljator.Services.Postavke;

namespace Brbljator.Services.Kvizovi;

// Znam se koristi samo za FlipCard, Odgovor za ostale tipove
public record OdgovorZahtjev(int FrazaID, string? Odgovor, bool? Znam);

// Ako je Greska postavljena, unos je neispravan i Tocno se ne gleda
public record RezultatProvjere(bool Tocno, string? Odgovor = null, string? Greska = null);

// L (Liskov): svaka izvedena klasa poštuje isti ugovor i može zamijeniti bilo koju drugu:
//  - uvijek vraća rezultat: ocjenu ili poruku o neispravnom unosu
//  - ne baca iznimku zbog neispravnog unosa
//  - ne mijenja ulazne podatke i ne sprema u bazu
public abstract class ProvjeraOdgovora
{
    public abstract bool Podrzava(TipKviza tip);

    // prihvaceni = svi prijevodi koji se priznaju za traženu frazu
    public abstract RezultatProvjere Provjeri(OdgovorZahtjev zahtjev, IReadOnlyCollection<string> prihvaceni);
}

// Korisnik sam procjenjuje je li znao
public class ProvjeraSamoprocjene : ProvjeraOdgovora
{
    public override bool Podrzava(TipKviza tip) => tip == TipKviza.FlipCard;

    public override RezultatProvjere Provjeri(OdgovorZahtjev zahtjev, IReadOnlyCollection<string> prihvaceni) =>
        zahtjev.Znam is { } znam
            ? new RezultatProvjere(znam)
            : new RezultatProvjere(false, Greska: "Označite znate li frazu.");
}

public class ProvjeraTeksta : ProvjeraOdgovora
{
    // SINGLETON: ista granica kao za unos fraze, iz zajedničkih postavki
    private static int Najvise => PostavkeBrbljatora.Instance.MaksDuljinaTeksta;

    public override bool Podrzava(TipKviza tip) =>
        tip is TipKviza.Abcd or TipKviza.Upisivanje or TipKviza.Povezivanje;

    public override RezultatProvjere Provjeri(OdgovorZahtjev zahtjev, IReadOnlyCollection<string> prihvaceni)
    {
        var odgovor = zahtjev.Odgovor?.Trim() ?? "";
        if (odgovor.Length == 0 || odgovor.Length > Najvise)
            return new RezultatProvjere(false, Greska: $"Unesite odgovor (najviše {Najvise} znakova).");

        var trazeni = Kviz.Normaliziraj(odgovor);
        return new RezultatProvjere(prihvaceni.Any(p => Kviz.Normaliziraj(p) == trazeni), odgovor);
    }
}
