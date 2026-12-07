using System.Text.Json.Serialization;
using Brbljator.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace Brbljator.Services.Kvizovi;

// Odabir je neobavezan; bez njega pitanja se biraju nasumično
public record NoviKvizZahtjev(TipKviza? Tip, int JezikID, int? BrojPitanja, NacinOdabira? Odabir);

// Jedno pitanje kako ga vidi preglednik.
// Znacenje se šalje samo za FlipCard, Opcije samo za ABCD.
public record PitanjeKviza(int FrazaId, string Tekst, string? Znacenje, string[]? Opcije);

// Ponudjeni postoje samo kod povezivanja: izmiješani prijevodi, odvojeni od fraza
public record KvizZaPrikaz(int Id, TipKviza Tip, List<PitanjeKviza> Pitanja, string[]? Ponudjeni);

// Kviz je postavljen ako je stvoren, inače Greska sadrži razlog
public record RezultatNovogKviza(KvizZaPrikaz? Kviz, string? Greska);

public enum StatusOdgovora { Uspjeh, NePostoji, VecOdgovoreno, Neispravno }

public record RezultatOdgovora(
    StatusOdgovora Status, bool? Tocno = null, string? TocanOdgovor = null, bool Zavrsen = false, string? Greska = null);

// SCRUM-25: rezultat na kraju kviza
public record StavkaRezultata(string Tekst, string Znacenje, string? Odgovor, bool? Tocno);

public record RezultatKviza(
    TipKviza Tip, bool Zavrsen, int BrojPitanja, int BrojTocnih, int Postotak, List<StavkaRezultata> Pitanja);

// Strategija odabira pitanja (vidi OdabirPitanja.cs)
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum NacinOdabira
{
    Nasumicno,
    PoGreskama
}

// S: jedino mjesto koje za kviz razgovara s bazom
public interface IKvizPodaci
{
    Task<List<Fraza>> FrazeAsync(int userId, int jezikId);

    // FrazaID -> koliko je puta na nju odgovoreno netočno
    Task<Dictionary<int, int>> GreskePoFraziAsync(int userId, int jezikId);

    Task DodajAsync(Kviz kviz);
    Task<Kviz?> SPitanjimaAsync(int kvizId, int userId);
    Task<IDbContextTransaction> ZapocniTransakcijuAsync();
    Task SpremiAsync();
}
