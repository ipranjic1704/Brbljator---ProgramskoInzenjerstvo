namespace Brbljator.Services.Kvizovi;

public static class KvizoviRegistracija
{
    public static IServiceCollection AddKvizovi(this IServiceCollection services)
    {
        services.AddScoped<ProvjeraOdgovora, ProvjeraSamoprocjene>();
        services.AddScoped<ProvjeraOdgovora, ProvjeraTeksta>();
        return services;
    }
}
