namespace Brbljator.Services.Postavke;

// SINGLETON (kreacijski obrazac)
// Problem: ista ograničenja bila su zakucana na više mjesta (300 znakova u PraviloDuljina
// i ProvjeraTeksta, 10 / 20 / 4 u kvizu). Promjena jednog broja značila je traženje po cijelom kodu.
// Rješenje: jedna instanca koja jednom pročita sekciju "Brbljator" iz appsettings.json
// i svima daje iste vrijednosti.
public sealed class PostavkeBrbljatora
{
    // Lazy<T>: objekt nastaje tek pri prvom pristupu i to je thread-safe
    private static readonly Lazy<PostavkeBrbljatora> instanca = new(() => new PostavkeBrbljatora());

    // Jedina pristupna točka
    public static PostavkeBrbljatora Instance => instanca.Value;

    // Najviše 300 jer su stupci u bazi [MaxLength(300)]
    public int MaksDuljinaTeksta { get; }
    public int ZadaniBrojPitanja { get; }
    public int NajvisePitanja { get; }
    public int BrojOpcijaAbcd { get; }

    // Privatni konstruktor: nitko izvan klase ne može napisati new PostavkeBrbljatora()
    private PostavkeBrbljatora()
    {
        var sekcija = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .Build()
            .GetSection("Brbljator");

        // Ako vrijednost nedostaje ili je besmislena, koristi se zadana
        MaksDuljinaTeksta = Math.Clamp(sekcija.GetValue("MaksDuljinaTeksta", 300), 1, 300);
        NajvisePitanja = Math.Max(1, sekcija.GetValue("NajvisePitanja", 20));
        ZadaniBrojPitanja = Math.Clamp(sekcija.GetValue("ZadaniBrojPitanja", 10), 1, NajvisePitanja);
        BrojOpcijaAbcd = Math.Max(2, sekcija.GetValue("BrojOpcijaAbcd", 4));
    }
}
