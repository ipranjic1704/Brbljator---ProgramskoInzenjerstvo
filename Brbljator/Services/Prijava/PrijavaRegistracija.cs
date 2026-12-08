namespace Brbljator.Services.Prijava;

// D: jedino mjesto na kojem se sučelja povezuju s konkretnim klasama
public static class PrijavaRegistracija
{
    public static IServiceCollection AddPrijava(this IServiceCollection services)
    {
        services.AddScoped<ICitanjeZaPrijavu, KorisnikRepozitorij>();
        services.AddScoped<IAdministracijaKorisnika, KorisnikRepozitorij>();
        services.AddScoped<IRacuni, KorisnikRepozitorij>();

        // ADAPTER: zamjena algoritma za lozinke = promjena samo ove linije
        services.AddSingleton<IHashLozinke, PasswordHasherAdapter>();

        // Redoslijed je važan: poruka o blokadi smije se vidjeti tek uz točnu lozinku
        services.AddScoped<ProvjeraPrijave, ProvjeraIspravneLozinke>();
        services.AddScoped<ProvjeraPrijave, ProvjeraBlokiranogRacuna>();

        // TEMPLATE METHOD: kontroleri ovise o nadklasi, a ne o konkretnoj podklasi
        services.AddScoped<IzmjenaRacuna<RegistracijaZahtjev>, Registracija>();
        services.AddScoped<IzmjenaRacuna<ProfilZahtjev>, UredjivanjeProfila>();

        services.AddScoped<IPrijavaServis, PrijavaServis>();
        services.AddSingleton<IKolacicServis, KolacicServis>();
        services.AddScoped<IAdminServis, AdminServis>();
        return services;
    }
}
