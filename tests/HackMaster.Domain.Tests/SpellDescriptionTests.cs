using HackMaster.Domain;

namespace HackMaster.Domain.Tests;

/// <summary>
/// Lectura de la descripción de un conjuro (F009, FR-010): el documento del usuario usa un Markdown
/// sencillo con párrafos, listas, tablas y cursivas. Los textos son de prueba, no del manual.
/// </summary>
public class SpellDescriptionTests
{
    [Fact]
    public void Each_Line_Is_Its_Own_Paragraph_And_Blank_Lines_Are_Skipped__FR010()
    {
        var blocks = SpellDescription.Parse("Primera frase.\n1. Uno.\r\nA. Otro.\n\n   \nÚltima.");

        Assert.Equal(["Primera frase.", "1. Uno.", "A. Otro.", "Última."], blocks.Cast<DescriptionParagraph>().Select(block => block.Text));
    }

    [Fact]
    public void Consecutive_Dash_Lines_Are_One_List__FR010()
    {
        var blocks = SpellDescription.Parse("Componentes:\n- Agua\n- Aire\nFin.\n- Otra");

        Assert.Equal(4, blocks.Count);
        Assert.Equal("Componentes:", Assert.IsType<DescriptionParagraph>(blocks[0]).Text);
        Assert.Equal(["Agua", "Aire"], Assert.IsType<DescriptionList>(blocks[1]).Items);
        Assert.Equal("Fin.", Assert.IsType<DescriptionParagraph>(blocks[2]).Text);
        Assert.Equal(["Otra"], Assert.IsType<DescriptionList>(blocks[3]).Items);
    }

    [Fact]
    public void A_Pipe_Table_Has_Header_And_Rows_Without_The_Separator__FR010()
    {
        var blocks = SpellDescription.Parse("Antes.\n| Nivel | Montura |\n| :--- | :--- |\n| 1-3 | mula |\n| 4-7 | caballo |\n\nDespués.");

        Assert.Equal(3, blocks.Count);
        var table = Assert.IsType<DescriptionTable>(blocks[1]);
        Assert.Equal(["Nivel", "Montura"], table.Header);
        Assert.Equal(2, table.Rows.Count);
        Assert.Equal(["1-3", "mula"], table.Rows[0]);
        Assert.Equal(["4-7", "caballo"], table.Rows[1]);
        Assert.Equal("Después.", Assert.IsType<DescriptionParagraph>(blocks[2]).Text);
    }

    [Fact]
    public void Table_Cells_Keep_Empty_Values_In_Their_Column__FR010()
    {
        var table = Assert.IsType<DescriptionTable>(Assert.Single(SpellDescription.Parse("| A | B | C |\n|---|---|---|\n| 1 |  | 3 |")));

        Assert.Equal(["1", "", "3"], table.Rows[0]);
    }

    [Fact]
    public void A_Table_That_Starts_With_The_Separator_Has_No_Header__Review_FR010()
    {
        var table = Assert.IsType<DescriptionTable>(Assert.Single(SpellDescription.Parse("| :--- | :--- |\n| clérigo | +1 |\n| mago | +2 |")));

        Assert.Empty(table.Header);
        Assert.Equal(2, table.Rows.Count);
        Assert.Equal(["clérigo", "+1"], table.Rows[0]);
    }

    [Fact]
    public void Only_The_Row_Right_After_The_Header_Is_A_Separator__Review_FR010()
    {
        var table = Assert.IsType<DescriptionTable>(Assert.Single(SpellDescription.Parse("| A | B |\n| --- | --- |\n| - | - |")));

        Assert.Equal(["-", "-"], Assert.Single(table.Rows));
    }

    [Fact]
    public void Only_One_Border_Bar_Is_Removed_On_Each_Side__Review_FR010()
    {
        var table = Assert.IsType<DescriptionTable>(Assert.Single(SpellDescription.Parse("| A | B |\n|---|---|\n|| x |")));

        Assert.Equal(["", "x"], table.Rows[0]);
    }

    [Fact]
    public void Empty_Or_Missing_Text_Has_No_Blocks__FR010()
    {
        Assert.Empty(SpellDescription.Parse(null));
        Assert.Empty(SpellDescription.Parse("  \n "));
    }

    [Fact]
    public void Single_Asterisks_Are_Emphasis_And_Double_Are_Strong__FR010()
    {
        var segments = SpellDescription.Inline("Como un *conjuro de muerte* o un **anillo de protección**.");

        Assert.Equal(
            [
                new InlineSegment("Como un ", InlineStyle.Plain),
                new InlineSegment("conjuro de muerte", InlineStyle.Emphasis),
                new InlineSegment(" o un ", InlineStyle.Plain),
                new InlineSegment("anillo de protección", InlineStyle.Strong),
                new InlineSegment(".", InlineStyle.Plain),
            ],
            segments);
    }

    [Theory]
    [InlineData("3 * 4 = 12")]
    [InlineData("Sin marcas")]
    [InlineData("Abierta *sin cerrar")]
    [InlineData("**sin cerrar")]
    public void Text_Without_A_Closed_Pair_Stays_As_Written__FR010(string text)
    {
        Assert.Equal([new InlineSegment(text, InlineStyle.Plain)], SpellDescription.Inline(text));
    }
}
