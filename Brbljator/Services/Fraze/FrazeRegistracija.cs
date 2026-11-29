namespace Brbljator.Services.Fraze;

// D: jedino mjesto na kojem se sučelja povezuju s konkretnim klasama
public static class FrazeRegistracija
{
    public static IServiceCollection AddFraze(this IServiceCollection services)
    {
        services.AddScoped<IFrazaCitanje, FrazaRepozitorij>();
        services.AddScoped<IFrazaPisanje, FrazaRepozitorij>();
        services.AddScoped<IJezikCitanje, JezikRepozitorij>();

        // Redoslijed registracije je redoslijed provjere
        services.AddScoped<PraviloFraze, PraviloJezikPostoji>();
        services.AddScoped<PraviloFraze, PraviloObaveznaPolja>();
        services.AddScoped<PraviloFraze, PraviloDuljina>();
        services.AddScoped<PraviloFraze, PraviloBezDuplikata>();

        services.AddScoped<IValidatorFraze, ValidatorFraze>();
        services.AddScoped<IFrazaServis, FrazaServis>();
        return services;
    }
}
