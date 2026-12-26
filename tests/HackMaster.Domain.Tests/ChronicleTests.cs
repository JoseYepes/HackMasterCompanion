using HackMaster.Domain;

namespace HackMaster.Domain.Tests;

/// <summary>Entradas y adjuntos de la crónica (F025; specs/028-cronica/spec.md).</summary>
public class ChronicleTests
{
    private static readonly string Id = new('a', 32);
    private static readonly byte[] Xlsx = [0x50, 0x4B, 0x03, 0x04, 1];

    private static ChronicleEntry Entry() => new(Id, "La cripta", new DateOnly(2026, 12, 20), "3 de Marpenoth", "Entramos.\nSalimos.", [new(new string('b', 32), "tesoro.xlsx")]);

    [Fact]
    public void An_Entry_Survives_Saving_And_Reading__F025_FR002()
    {
        var entry = Entry();

        var read = ChronicleEntry.Read(ChronicleEntry.CurrentSchemaVersion, entry.Write())!;

        Assert.Null(entry.Problem());
        Assert.Equal(entry.Files, read.Files);
        Assert.Equal(entry, read with { Files = entry.Files });
        Assert.Contains("\"playedOn\":\"2026-12-20\"", entry.Write(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(2, null)]
    [InlineData(1, null)]
    [InlineData(1, "{")]
    [InlineData(1, "{}")]
    [InlineData(1, "null")]
    public void What_Cannot_Be_Read_Is_Not_An_Entry__F025(int version, string? payload)
    {
        Assert.Null(ChronicleEntry.Read(version, payload));
        Assert.Null(ChronicleEntry.Read(2, Entry().Write()));
    }

    [Fact]
    public void Each_Limit_Is_Explained__F025_FR002_FR006()
    {
        var file = Entry().Files[0];
        Assert.All(
            new (ChronicleEntry Entry, string Word)[]
            {
                (Entry() with { Id = "otra/cosa" }, "identificador"),
                (Entry() with { PlayedOn = default }, "fecha"),
                (Entry() with { Title = "  " }, "título"),
                (Entry() with { Title = new string('x', 121) }, "120"),
                (Entry() with { WorldDate = new string('x', 61) }, "60"),
                (Entry() with { Text = new string('x', 20001) }, "20000"),
                (Entry() with { Files = [file, file] }, "repetido"),
                (Entry() with { Files = [file with { Name = "../tesoro.xlsx" }] }, "adjunto"),
                (Entry() with { Files = [.. Enumerable.Range(0, 11).Select(i => new ChronicleFile(i.ToString("x32"), "mapa.jpg"))] }, "10"),
            },
            test => Assert.Contains(test.Word, test.Entry.Problem(), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("tesoro.xlsx", new byte[] { 0x50, 0x4B, 0x03, 0x04 }, true)]
    [InlineData("TESORO.XLSX", new byte[] { 0x50, 0x4B, 0x03, 0x04 }, true)]
    [InlineData("tesoro.xls", new byte[] { 0xD0, 0xCF, 0x11, 0xE0 }, true)]
    [InlineData("mapa.jpg", new byte[] { 0xFF, 0xD8, 0xFF }, true)]
    [InlineData("tesoro.xlsm", new byte[] { 0x50, 0x4B, 0x03, 0x04 }, false)]
    [InlineData("pagina.html", new byte[] { 0x3C }, false)]
    [InlineData("mapa.jpg", new byte[] { 0x50, 0x4B, 0x03, 0x04 }, false)]
    [InlineData("tesoro.xlsx", new byte[] { 0x3C, 0x68 }, false)]
    [InlineData("tesoro.xlsx", new byte[0], false)]
    public void Only_Images_And_Excel_Are_Attached__F025_FR006(string name, byte[] content, bool valid) =>
        Assert.Equal(valid, new ChronicleUpload(Id, name, content).Problem() is null);

    [Fact]
    public void A_File_Has_A_Maximum_Size__F025_FR006()
    {
        byte[] Sized(int size)
        {
            var content = new byte[size];
            Xlsx.CopyTo(content, 0);
            return content;
        }

        Assert.Null(new ChronicleUpload(Id, "t.xlsx", Sized(ChronicleUpload.MaxBytes)).Problem());
        Assert.Contains("1 MB", new ChronicleUpload(Id, "t.xlsx", Sized(ChronicleUpload.MaxBytes + 1)).Problem(), StringComparison.Ordinal);
    }
}
