using Brbljator.Services.Kvizovi;

namespace Brbljator.Services.Statistike;

public static class StatistikaRegistracija
{
    public static IServiceCollection AddStatistika(this IServiceCollection services)
    {
        services.AddScoped<IStatistikaCitanje, StatistikaRepozitorij>();
        services.AddScoped<IStatistikaPisanje, StatistikaRepozitorij>();
        services.AddScoped<IReakcijaNaZavrsenKviz, AzuriranjeStatistike>();
        return services;
    }
}
