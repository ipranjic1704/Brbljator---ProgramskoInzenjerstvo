using Brbljator.Models;
using Brbljator.Services.Kvizovi;

namespace Brbljator.Services.Statistike;

// OBSERVER (ponašajni obrazac) – pretplatnik na događaj "kviz je završen"
// SCRUM-28: statistika se ažurira sama kad je kviz završen
public class AzuriranjeStatistike(IStatistikaPisanje statistika) : IReakcijaNaZavrsenKviz
{
    public Task ObradiAsync(Kviz kviz) =>
        statistika.ZabiljeziKvizAsync(
            kviz.UserID,
            kviz.JezikID,
            kviz.Pitanja.Count,
            kviz.Pitanja.Count(p => p.Tocno == true));
}
