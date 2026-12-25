using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace HackMaster.Web.Tests;

/// <summary>
/// Lee los colores de un PNG de 8 bits con transparencia, como los que genera
/// <c>tools/Icons/New-AppIcons.ps1</c>, sin añadir un paquete de imágenes (F018).
/// </summary>
internal sealed class PngPixels
{
    private const int BytesPerPixel = 4;
    private readonly byte[] _pixels;

    private PngPixels(int width, int height, byte[] pixels) => (Width, Height, _pixels) = (width, height, pixels);

    public int Width { get; }

    public int Height { get; }

    /// <summary>Color <c>#rrggbb</c> de un punto, en tanto por uno del ancho y del alto.</summary>
    public string Color(double x, double y) => Pixel((int)(x * Width), (int)(y * Height));

    /// <summary>Color <c>#rrggbb</c> de un píxel, que tiene que ser opaco.</summary>
    public string Pixel(int x, int y)
    {
        var start = ((y * Width) + x) * BytesPerPixel;
        Assert.True(_pixels[start + 3] == 255, $"El píxel ({x}, {y}) es transparente.");
        return "#" + Convert.ToHexStringLower(_pixels.AsSpan(start, 3));
    }

    public static PngPixels Read(string path)
    {
        var file = File.ReadAllBytes(path);
        var (width, height) = (0, 0);
        using var compressed = new MemoryStream();
        for (var position = 8; position < file.Length;)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(position));
            var data = file.AsSpan(position + 8, length);
            switch (Encoding.ASCII.GetString(file, position + 4, 4))
            {
                case "IHDR":
                    width = BinaryPrimitives.ReadInt32BigEndian(data);
                    height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                    Assert.True(data[8] == 8 && data[9] == 6 && data[12] == 0, $"{path}: se esperaba un PNG RGBA de 8 bits sin entrelazar.");
                    break;
                case "IDAT":
                    compressed.Write(data);
                    break;
            }

            position += length + 12;
        }

        compressed.Position = 0;
        using var zlib = new ZLibStream(compressed, CompressionMode.Decompress);
        var stride = width * BytesPerPixel;
        var pixels = new byte[stride * height];
        var previous = new byte[stride];
        var row = new byte[stride];
        for (var y = 0; y < height; y++)
        {
            var filter = zlib.ReadByte();
            zlib.ReadExactly(row);
            for (var i = 0; i < stride; i++)
            {
                var left = i >= BytesPerPixel ? row[i - BytesPerPixel] : 0;
                var up = previous[i];
                var corner = i >= BytesPerPixel ? previous[i - BytesPerPixel] : 0;
                row[i] += (byte)(filter switch
                {
                    0 => 0,
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => Paeth(left, up, corner),
                    _ => throw new InvalidDataException($"{path}: filtro {filter} desconocido."),
                });
            }

            row.CopyTo(pixels, y * stride);
            row.CopyTo(previous, 0);
        }

        return new PngPixels(width, height, pixels);
    }

    private static int Paeth(int left, int up, int corner)
    {
        var estimate = left + up - corner;
        var (a, b, c) = (Math.Abs(estimate - left), Math.Abs(estimate - up), Math.Abs(estimate - corner));
        return a <= b && a <= c ? left : b <= c ? up : corner;
    }
}
