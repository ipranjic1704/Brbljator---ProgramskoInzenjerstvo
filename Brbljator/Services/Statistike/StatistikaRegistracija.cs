using Brbljator.Services.Kvizovi;

namespace Brbljator.Services.Statistike;

public static class StatistikaRegistracija
{
    public static IServiceCollection AddStatistika(this IServiceCollection services)
    {
        services.AddScoped<IStatistikaCitanje, StatistikaRepozitorij>();
        services.AddScoped<IStatistikaPisanje, StatistikaRepozitorij>();
        services.AddScoped<INizUcenjaCitanje, NizUcenjaRepozitorij>();
        services.AddScoped<INizUcenjaPisanje, NizUcenjaRepozitorij>();

        // OBSERVER: pretplata na završen kviz. Novi pretplatnik = nova klasa + jedna linija ovdje.
        services.AddScoped<IReakcijaNaZavrsenKviz, AzuriranjeStatistike>();
        services.AddScoped<IReakcijaNaZavrsenKviz, AzuriranjeNizaUcenja>();
        return services;
    }
}
