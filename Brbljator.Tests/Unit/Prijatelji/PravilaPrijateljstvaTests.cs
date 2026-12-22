using Brbljator.Services.Prijatelji;

namespace Brbljator.Tests.Unit.Prijatelji;

// UNIT TESTOVI za PravilaPrijateljstva (SCRUM-77, SCRUM-78).
// Pravila su čista logika bez baze, pa nisu potrebni lažni objekti.
public class PravilaPrijateljstvaTests
{
    [Theory]
    [InlineData("  Ana  ", "ana")]
    [InlineData("MARKO", "marko")]
    public void NormalizirajUpit_MicePrazninaISvodiNaMalaSlova(string unos, string ocekivano) =>
        Assert.Equal(ocekivano, PravilaPrijateljstva.NormalizirajUpit(unos));

    [Fact]
    public void ProvjeriUpit_DovoljnoDug_VracaNull() =>
        Assert.Null(PravilaPrijateljstva.ProvjeriUpit("an"));

    [Theory]
    [InlineData("a")]
    [InlineData("   ")]
    [InlineData("")]
    public void ProvjeriUpit_Prekratak_VracaPoruku(string upit) =>
        Assert.Equal("Upišite barem 2 znaka za pretragu.", PravilaPrijateljstva.ProvjeriUpit(upit));

    [Fact]
    public void ProvjeriUpit_Predug_VracaPoruku()
    {
        var greska = PravilaPrijateljstva.ProvjeriUpit(new string('a', 51));

        Assert.Equal("Upit smije imati najviše 50 znakova.", greska);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public void Par_BezObziraNaRedoslijed_VracaIstiUredeniPar(int prvi, int drugi) =>
        Assert.Equal((1, 2), PravilaPrijateljstva.Par(prvi, drugi));

    [Fact]
    public void ProvjeriZahtjev_NovoPrijateljstvo_VracaNull() =>
        Assert.Null(PravilaPrijateljstva.ProvjeriZahtjev(1, 2, null));

    [Fact]
    public void ProvjeriZahtjev_SamSebi_VracaPoruku() =>
        Assert.Equal("Ne možete dodati sami sebe.", PravilaPrijateljstva.ProvjeriZahtjev(1, 1, null));

    [Fact]
    public void ProvjeriZahtjev_VecPrijatelji_VracaPoruku() =>
        Assert.Equal("Već ste prijatelji.",
            PravilaPrijateljstva.ProvjeriZahtjev(1, 2, StatusPrijateljstva.Prihvaceno));

    [Fact]
    public void ProvjeriZahtjev_ZahtjevCeka_VracaPoruku() =>
        Assert.Equal("Zahtjev je već poslan i čeka odgovor.",
            PravilaPrijateljstva.ProvjeriZahtjev(1, 2, StatusPrijateljstva.Zatrazeno));

    [Fact]
    public void ProvjeriZahtjev_RanijeOdbijen_SmijeSePoslatiPonovno() =>
        Assert.Null(PravilaPrijateljstva.ProvjeriZahtjev(1, 2, StatusPrijateljstva.Odbijeno));

    [Fact]
    public void ProvjeriOdgovor_PrimateljOdgovaraNaZahtjev_VracaNull() =>
        Assert.Null(PravilaPrijateljstva.ProvjeriOdgovor(2, 2, StatusPrijateljstva.Zatrazeno));

    [Fact]
    public void ProvjeriOdgovor_TudiZahtjev_VracaPoruku() =>
        Assert.Equal("Na zahtjev smije odgovoriti samo primatelj.",
            PravilaPrijateljstva.ProvjeriOdgovor(2, 1, StatusPrijateljstva.Zatrazeno));

    [Theory]
    [InlineData(StatusPrijateljstva.Prihvaceno)]
    [InlineData(StatusPrijateljstva.Odbijeno)]
    public void ProvjeriOdgovor_NemaZahtjevaNaCekanju_VracaPoruku(StatusPrijateljstva status) =>
        Assert.Equal("Nema zahtjeva koji čeka odgovor.",
            PravilaPrijateljstva.ProvjeriOdgovor(2, 2, status));
}
