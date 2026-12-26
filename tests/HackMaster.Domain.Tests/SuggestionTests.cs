namespace HackMaster.Domain.Tests;

/// <summary>Sugerencias de mejora (F021): qué se admite.</summary>
public class SuggestionTests
{
    private static readonly Suggestion Valid = new(new string('a', 32), "Falta un botón", "fichas/c1", "a1b2c3d", false, [0xFF, 0xD8, 0xFF, 0xE0]);

    [Fact]
    public void A_Complete_Suggestion_Is_Valid__F021_FR001()
    {
        Assert.Null(Valid.Problem());
        Assert.Null((Valid with { Image = null, Screen = "" }).Problem());
        Assert.Null((Valid with { Text = new string('x', Suggestion.MaxTextLength) }).Problem());
    }

    public static TheoryData<Suggestion> Wrong => new()
    {
        Valid with { Id = "../otro" },
        Valid with { Id = null! },
        Valid with { Text = " \n " },
        Valid with { Text = null! },
        Valid with { Text = new string('x', Suggestion.MaxTextLength + 1) },
        Valid with { Screen = "`\n@alguien" },
        Valid with { Screen = null! },
        Valid with { Version = "" },
        Valid with { Version = "1`2" },
        Valid with { Image = [] },
        Valid with { Image = [0x89, 0x50, 0x4E, 0x47] },
        Valid with { Image = [0xFF, 0xD8, 0xFF, .. new byte[Suggestion.MaxImageBytes]] },
    };

    [Theory]
    [MemberData(nameof(Wrong))]
    public void Anything_Else_Is_Rejected__F021_FR005(Suggestion suggestion) => Assert.NotNull(suggestion.Problem());

    [Theory]
    [InlineData("fichas/c1", "fichas/c1")]
    [InlineData("/dados?f=2d6", "dados")]
    [InlineData("", "")]
    [InlineData(null, "")]
    [InlineData("algo raro\n`x`", "")]
    public void Screen_Comes_From_The_Address_Without_Parameters__F021_FR003(string? path, string expected) =>
        Assert.Equal(expected, Suggestion.ScreenFrom(path));
}
