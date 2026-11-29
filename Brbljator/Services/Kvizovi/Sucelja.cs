using Brbljator.Models;

namespace Brbljator.Services.Kvizovi;

public record NoviKvizZahtjev(TipKviza? Tip, int JezikID, int? BrojPitanja);

// Znam se koristi samo za FlipCard, Odgovor za ostale tipove
public record OdgovorZahtjev(int FrazaID, string? Odgovor, bool? Znam);

public record PitanjePrikaz(int FrazaId, string Tekst, string? Znacenje, string[]? Opcije);

public record KvizPrikaz(int Id, TipKviza Tip, List<PitanjePrikaz> Pitanja, string[]? Ponudjeni);

public record OdgovorPrikaz(bool Tocno, string TocanOdgovor, bool Zavrsen);

public enum StatusRezultata { Uspjeh, Neispravno, NijePronadjeno, VecOdgovoreno }

// Ishod operacije bez ovisnosti o HTTP-u
public record Rezultat<T>(StatusRezultata Status, T? Vrijednost, string? Poruka)
{
    public static Rezultat<T> Uspjeh(T vrijednost) => new(StatusRezultata.Uspjeh, vrijednost, null);
    public static Rezultat<T> Greska(StatusRezultata status, string poruka) => new(status, default, poruka);
}

// I (Interface Segregation): svaki korisnik sučelja dobiva samo ono što mu treba
public interface IFrazeZaKviz
{
    Task<List<Fraza>> DohvatiAsync(int userId, int jezikId);
}

public interface IKvizRepozitorij
{
    Task<Kviz?> NadjiAsync(int kvizId, int userId);
    Task DodajAsync(Kviz kviz);
    Task SpremiAsync();
}

public interface IStvaranjeKviza
{
    Task<Rezultat<KvizPrikaz>> StvoriAsync(int userId, NoviKvizZahtjev zahtjev);
}

public interface IOdgovaranjeNaKviz
{
    Task<Rezultat<OdgovorPrikaz>> OdgovoriAsync(int userId, int kvizId, OdgovorZahtjev zahtjev);
}
