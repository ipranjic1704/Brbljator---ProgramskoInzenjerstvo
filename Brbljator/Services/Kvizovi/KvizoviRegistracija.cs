namespace Brbljator.Services.Kvizovi;

public static class KvizoviRegistracija
{
    public static IServiceCollection AddKvizovi(this IServiceCollection services)
    {
        services.AddScoped<IKvizPodaci, KvizRepozitorij>();

        // Provjera odgovora po tipu kviza
        services.AddScoped<ProvjeraOdgovora, ProvjeraSamoprocjene>();
        services.AddScoped<ProvjeraOdgovora, ProvjeraTeksta>();

        // FACTORY METHOD: novi tip kviza = nova podklasa + jedna linija ovdje
        services.AddSingleton<SastavljacKviza, FlipCardSastavljac>();
        services.AddSingleton<SastavljacKviza, AbcdSastavljac>();
        services.AddSingleton<SastavljacKviza, UpisivanjeSastavljac>();
        services.AddSingleton<SastavljacKviza, PovezivanjeSastavljac>();

        // STRATEGY: novi način odabira pitanja = nova klasa + jedna linija ovdje
        services.AddScoped<IOdabirPitanja, NasumicanOdabir>();
        services.AddScoped<IOdabirPitanja, OdabirPoGreskama>();

        // FACADE: obična klasa u DI spremniku, kao NarudzbaFasada na vježbama
        services.AddScoped<KvizFasada>();
        return services;
    }
}
