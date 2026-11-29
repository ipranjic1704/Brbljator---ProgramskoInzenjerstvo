namespace Brbljator.Services.Prijava;

// D: jedino mjesto na kojem se sučelja povezuju s konkretnim klasama
public static class PrijavaRegistracija
{
    public static IServiceCollection AddPrijava(this IServiceCollection services)
    {
        services.AddScoped<ICitanjeZaPrijavu, KorisnikRepozitorij>();
        services.AddScoped<IAdministracijaKorisnika, KorisnikRepozitorij>();
        services.AddSingleton<IProvjeraLozinke, HasherLozinke>();

        // Redoslijed je važan: poruka o blokadi smije se vidjeti tek uz točnu lozinku
        services.AddScoped<ProvjeraPrijave, ProvjeraIspravneLozinke>();
        services.AddScoped<ProvjeraPrijave, ProvjeraBlokiranogRacuna>();

        services.AddScoped<IPrijavaServis, PrijavaServis>();
        services.AddSingleton<IKolacicServis, KolacicServis>();
        services.AddScoped<IAdminServis, AdminServis>();
        return services;
    }
}
