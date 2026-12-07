using Brbljator.Models;
using Brbljator.Services.Kvizovi;

namespace Brbljator.Services.Statistike;

// OBSERVER (ponašajni obrazac) – drugi pretplatnik na događaj "kviz je završen"
// Prvi je AzuriranjeStatistike. Onaj tko objavljuje događaj (kviz) ne zna da ijedan od njih postoji.
// Pretplata = registracija u StatistikaRegistracija.AddStatistika().
public class AzuriranjeNizaUcenja(INizUcenjaPisanje nizovi) : IReakcijaNaZavrsenKviz
{
    public async Task ObradiAsync(Kviz kviz)
    {
        // Lokalni datum: poslužitelj i korisnici su u istoj vremenskoj zoni
        var danas = DateOnly.FromDateTime(DateTime.Now);
        var niz = await nizovi.NadjiIliStvoriAsync(kviz.UserID);

        if (niz.ZadnjiDan == danas)
            return;   // današnji dan je već uračunat

        niz.TrenutniNiz = niz.ZadnjiDan == danas.AddDays(-1) ? niz.TrenutniNiz + 1 : 1;
        niz.NajduljiNiz = Math.Max(niz.NajduljiNiz, niz.TrenutniNiz);
        niz.ZadnjiDan = danas;

        await nizovi.SpremiAsync();
    }
}
