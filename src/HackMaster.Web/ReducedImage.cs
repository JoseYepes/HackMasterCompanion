using Microsoft.AspNetCore.Components.Forms;

namespace HackMaster.Web;

/// <summary>Imágenes elegidas en el dispositivo, reducidas y pasadas a JPEG, lo que quita sus datos ocultos (F021, F025).</summary>
public static class ReducedImage
{
    /// <summary>Lado mayor al enviarla: se lee bien y ocupa poco.</summary>
    public const int MaxSide = 1600;

    /// <summary>El navegador no avisa si no puede abrir una imagen: pasado este tiempo, se da por ilegible.</summary>
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(15);

    /// <summary>La imagen reducida; falla con <see cref="IOException"/> si aun así pasa de <paramref name="maxBytes"/>.</summary>
    public static async Task<byte[]> ReadAsync(IBrowserFile file, int maxSide, int maxBytes)
    {
        var reduced = await file.RequestImageFileAsync("image/jpeg", maxSide, maxSide).AsTask().WaitAsync(ReadTimeout);
        return await ReadBytesAsync(reduced, maxBytes);
    }

    /// <summary>El archivo tal cual; falla con <see cref="IOException"/> si pasa de <paramref name="maxBytes"/>.</summary>
    public static async Task<byte[]> ReadBytesAsync(IBrowserFile file, int maxBytes)
    {
        using var content = new MemoryStream();
        await using var stream = file.OpenReadStream(maxBytes);
        await stream.CopyToAsync(content);
        return content.ToArray();
    }
}
