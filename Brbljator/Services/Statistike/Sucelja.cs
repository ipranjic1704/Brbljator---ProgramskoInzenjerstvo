namespace Brbljator.Services.Statistike;

public record StatistikaPrikaz(string Jezik, int BrojKvizova, int BrojPitanja, int BrojTocnih, DateTime ZadnjiKviz);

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
