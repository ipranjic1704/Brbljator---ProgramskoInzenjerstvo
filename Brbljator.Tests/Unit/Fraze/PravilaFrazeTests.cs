using Brbljator.Models;
using Brbljator.Services.Fraze;
using NSubstitute;

namespace Brbljator.Tests.Unit.Fraze;

// UNIT TESTOVI: svako pravilo za frazu i ValidatorFraze koji ih izvršava redom.
// Repozitoriji su zamijenjeni lažnim objektima (mock).
public class PravilaFrazeTests
{
    private static Fraza F(string tekst = "hello", string znacenje = "pozdrav", int jezik = 1, int id = 0) =>
        new() { FrazaID = id, UserID = 7, JezikID = jezik, Tekst = tekst, Znacenje = znacenje };

    [Fact]
    public async Task PraviloJezikPostoji_PostojeciJezik_NemaGreske()
    {
        var jezici = Substitute.For<IJezikCitanje>();
        jezici.PostojiAsync(1).Returns(true);

        Assert.Null(await new PraviloJezikPostoji(jezici).ProvjeriAsync(F()));
    }

    [Fact]
    public async Task PraviloJezikPostoji_NepostojeciJezik_VracaPoruku()
    {
        var jezici = Substitute.For<IJezikCitanje>();
        jezici.PostojiAsync(1).Returns(false);

        Assert.Equal("Odaberite jezik.", await new PraviloJezikPostoji(jezici).ProvjeriAsync(F()));
    }

    [Theory]
    [InlineData("", "pozdrav")]
    [InlineData("hello", "")]
    public async Task PraviloObaveznaPolja_PrazanTekstIliZnacenje_VracaGresku(string tekst, string znacenje)
    {
        Assert.Equal("Unesite frazu i prijevod.", await new PraviloObaveznaPolja().ProvjeriAsync(F(tekst, znacenje)));
    }

    [Fact]
    public async Task PraviloObaveznaPolja_PopunjenaPolja_NemaGreske()
    {
        Assert.Null(await new PraviloObaveznaPolja().ProvjeriAsync(F()));
    }

    [Fact]
    public async Task PraviloDuljina_DoGranice300_Prolazi()
    {
        var tekst = new string('a', 300);
        Assert.Null(await new PraviloDuljina().ProvjeriAsync(F(tekst, "x")));
    }

    [Theory]
    [InlineData(301, 1, null)]
    [InlineData(1, 301, null)]
    [InlineData(1, 1, 301)]
    public async Task PraviloDuljina_Preko300_VracaGresku(int tekst, int znacenje, int? situacija)
    {
        var fraza = F(new string('a', tekst), new string('b', znacenje));
        fraza.Situacija = situacija is null ? null : new string('c', situacija.Value);

        var greska = await new PraviloDuljina().ProvjeriAsync(fraza);

        Assert.Equal("Svako polje smije imati najviše 300 znakova.", greska);
    }

    [Fact]
    public async Task PraviloBezDuplikata_IstaFrazaIstoZnacenje_VracaGresku()
    {
        var fraze = Substitute.For<IFrazaCitanje>();
        fraze.ParoviAsync(7, 1).Returns(new List<ParFraze> { new(10, "Hello", "POZDRAV") });

        var greska = await new PraviloBezDuplikata(fraze).ProvjeriAsync(F("hello", "pozdrav"));

        Assert.Equal("Već imate ovu frazu s istim značenjem.", greska);
    }

    [Fact]
    public async Task PraviloBezDuplikata_IstaFrazaDrugoZnacenje_Prolazi()
    {
        var fraze = Substitute.For<IFrazaCitanje>();
        fraze.ParoviAsync(7, 1).Returns(new List<ParFraze> { new(10, "hello", "bok") });

        Assert.Null(await new PraviloBezDuplikata(fraze).ProvjeriAsync(F("hello", "pozdrav")));
    }

    [Fact]
    public async Task PraviloBezDuplikata_UredivanjeSamogSebe_NijeDuplikat()
    {
        var fraze = Substitute.For<IFrazaCitanje>();
        fraze.ParoviAsync(7, 1).Returns(new List<ParFraze> { new(5, "hello", "pozdrav") });

        // Fraza s Id = 5 se uređuje; njezin stari zapis ne smije se uspoređivati sama sa sobom
        Assert.Null(await new PraviloBezDuplikata(fraze).ProvjeriAsync(F("hello", "pozdrav", id: 5)));
    }

    [Fact]
    public async Task ValidatorFraze_VracaPrvuGresku_IPravilaIdaRedom()
    {
        var prvo = Substitute.For<PraviloFraze>();
        prvo.ProvjeriAsync(Arg.Any<Fraza>()).Returns(Task.FromResult<string?>(null));
        var drugo = Substitute.For<PraviloFraze>();
        drugo.ProvjeriAsync(Arg.Any<Fraza>()).Returns(Task.FromResult<string?>("druga greška"));
        var trece = Substitute.For<PraviloFraze>();
        trece.ProvjeriAsync(Arg.Any<Fraza>()).Returns(Task.FromResult<string?>("treća greška"));

        var validator = new ValidatorFraze([prvo, drugo, trece]);

        Assert.Equal("druga greška", await validator.ProvjeriAsync(F()));
        await trece.DidNotReceive().ProvjeriAsync(Arg.Any<Fraza>());
    }

    [Fact]
    public async Task ValidatorFraze_BezGresaka_VracaNull()
    {
        var pravilo = Substitute.For<PraviloFraze>();
        pravilo.ProvjeriAsync(Arg.Any<Fraza>()).Returns(Task.FromResult<string?>(null));

        Assert.Null(await new ValidatorFraze([pravilo]).ProvjeriAsync(F()));
    }
}
