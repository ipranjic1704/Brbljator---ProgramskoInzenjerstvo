using Brbljator.Services.Fraze;
using NSubstitute;

namespace Brbljator.Tests.Unit.Fraze;

// UNIT TEST: svaki DECORATOR dobiva lažni popis (IPopisFraza) i provjerava samo svoj dodatak.
public class FilteriFrazaTests
{
    private static readonly List<FrazaPrikaz> Ulaz =
    [
        new(1, "Dog", "pas", null, 1, "Engleski"),
        new(2, "čaj", "tea", null, 2, "Njemački"),
        new(3, "Cat", "mačka", null, 1, "Engleski"),
        new(4, "bread", "kruh", null, 1, "Engleski")
    ];

    private static IPopisFraza Lazni(List<FrazaPrikaz> fraze)
    {
        var popis = Substitute.For<IPopisFraza>();
        popis.DohvatiAsync(7).Returns(fraze);
        return popis;
    }

    [Fact]
    public async Task SveFraze_DelegiraCitanjuRepozitorija()
    {
        var citanje = Substitute.For<IFrazaCitanje>();
        citanje.ZaKorisnikaAsync(7).Returns(Ulaz);

        var rezultat = await new SveFraze(citanje).DohvatiAsync(7);

        Assert.Equal(4, rezultat.Count);
        await citanje.Received(1).ZaKorisnikaAsync(7);
    }

    [Fact]
    public async Task FilterPoJeziku_OstavljaSamoOdabraniJezik()
    {
        var rezultat = await new FilterPoJeziku(Lazni(Ulaz), 1).DohvatiAsync(7);

        Assert.Equal(new[] { 1, 3, 4 }, rezultat.Select(f => f.Id).ToArray());
    }

    [Fact]
    public async Task FilterPoJeziku_NepostojeciJezik_VracaPrazno()
    {
        var rezultat = await new FilterPoJeziku(Lazni(Ulaz), 99).DohvatiAsync(7);

        Assert.Empty(rezultat);
    }

    [Theory]
    [InlineData("DOG", new[] { 1 })]          // velika i mala slova
    [InlineData("mačk", new[] { 3 })]         // dijakritici su bitni
    [InlineData("tea", new[] { 2 })]          // pretraga i po značenju
    [InlineData("xyz", new int[0])]
    public async Task FilterPretrage_TraziPoTekstuIliZnacenju(string pojam, int[] ocekivano)
    {
        var rezultat = await new FilterPretrage(Lazni(Ulaz), pojam).DohvatiAsync(7);

        Assert.Equal(ocekivano, rezultat.Select(f => f.Id).ToArray());
    }

    [Fact]
    public async Task SortiranjePoJeziku_SortiraPoJezikuPaPoTekstuBezObziraNaVelikaSlova()
    {
        var rezultat = await new SortiranjePoJeziku(Lazni(Ulaz)).DohvatiAsync(7);

        // Engleski: bread (4), Cat (3), Dog (1) abecedno bez obzira na velika slova; pa Njemački (2)
        Assert.Equal(new[] { 4, 3, 1, 2 }, rezultat.Select(f => f.Id).ToArray());
    }

    [Fact]
    public async Task Dekoratori_SeMoguseSlagati()
    {
        var citanje = Substitute.For<IFrazaCitanje>();
        citanje.ZaKorisnikaAsync(7).Returns(Ulaz);

        IPopisFraza popis = new SortiranjePoJeziku(new FilterPretrage(new FilterPoJeziku(new SveFraze(citanje), 1), "a"));

        var rezultat = await popis.DohvatiAsync(7);

        // Jezik 1: Dog (1), Cat (3), bread (4). Pretraga gleda i značenje, pa "pas" (Dog) ima "a" i ostaje.
        // Abecedno po tekstu: bread (4), Cat (3), Dog (1)
        Assert.Equal(new[] { 4, 3, 1 }, rezultat.Select(f => f.Id).ToArray());
    }
}
