using Brbljator.Models;

namespace Brbljator.Services.Statistike;

public record StatistikaPrikaz(string Jezik, int BrojKvizova, int BrojPitanja, int BrojTocnih, DateTime ZadnjiKviz);

public record NizPrikaz(int Trenutni, int Najdulji);

// I (Interface Segregation): prikaz statistike samo čita,
// a ažuriranje nakon kviza samo piše.
public interface IStatistikaCitanje
{
    Task<List<StatistikaPrikaz>> ZaKorisnikaAsync(int userId);
}

public interface IStatistikaPisanje
{
    Task ZabiljeziKvizAsync(int userId, int jezikId, int brojPitanja, int brojTocnih);
}

public interface INizUcenjaCitanje
{
    Task<NizPrikaz> ZaKorisnikaAsync(int userId, DateOnly danas);
}

public interface INizUcenjaPisanje
{
    // Postojeći redak ili novi (još nespremljen) za korisnika koji nikad nije završio kviz
    Task<NizUcenja> NadjiIliStvoriAsync(int userId);

    Task SpremiAsync();
}
