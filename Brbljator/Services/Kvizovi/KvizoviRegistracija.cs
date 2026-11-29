namespace Brbljator.Services.Kvizovi;

// D: jedino mjesto na kojem se sučelja povezuju s konkretnim klasama
public static class KvizoviRegistracija
{
    public static IServiceCollection AddKvizovi(this IServiceCollection services)
    {
        services.AddScoped<IFrazeZaKviz, FrazeZaKviz>();
        services.AddScoped<IKvizRepozitorij, KvizRepozitorij>();

        // Nova vrsta kviza dodaje se ovdje
        services.AddScoped<VrstaKviza, FlipCardKviz>();
        services.AddScoped<VrstaKviza, AbcdKviz>();
        services.AddScoped<VrstaKviza, UpisivanjeKviz>();
        services.AddScoped<VrstaKviza, PovezivanjeKviz>();

        services.AddScoped<IStvaranjeKviza, StvaranjeKviza>();
        services.AddScoped<IOdgovaranjeNaKviz, OdgovaranjeNaKviz>();
        return services;
    }
}
