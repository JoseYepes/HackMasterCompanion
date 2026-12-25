using System.Runtime.CompilerServices;
using Microsoft.Playwright;

namespace HackMaster.Web.Tests.E2E;

/// <summary>
/// Registro de pasos con capturas de cada página, para entender un fallo sin repetirlo (F017 FR-005). Se
/// graba solo si <c>HACKMASTER_TRACES</c> tiene una carpeta; se abre en https://trace.playwright.dev.
/// </summary>
public static class BrowserTraces
{
    public const string Variable = "HACKMASTER_TRACES";

    private static readonly ConditionalWeakTable<IBrowserContext, string> Names = [];
    private static int _number;

    private static string? Folder => Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } folder ? folder : null;

    public static async Task StartAsync(IBrowserContext context, string test)
    {
        if (Folder is not null)
        {
            // Sin copias de la página: guardarían también los 15 MB de la aplicación en cada registro.
            await context.Tracing.StartAsync(new TracingStartOptions { Title = test, Screenshots = true });
            Names.Add(context, test);
        }
    }

    /// <summary>Guarda los de las páginas que siguen abiertas: una prueba que falla no llega a cerrar la suya.</summary>
    public static async Task SaveAsync(IBrowser browser)
    {
        foreach (var context in browser.Contexts.ToList())
        {
            if (Folder is { } folder && Names.TryGetValue(context, out var test))
            {
                try
                {
                    await context.Tracing.StopAsync(new TracingStopOptions
                    {
                        Path = Path.Combine(folder, $"{Interlocked.Increment(ref _number):000}-{test}.zip"),
                    });
                }
                catch (Exception e) when (e is PlaywrightException or IOException)
                {
                    // El registro es una ayuda: no guardarlo no puede hacer fallar una prueba que ha pasado.
                    Console.Error.WriteLine($"No se ha guardado el registro de {test}: {e.Message}");
                }
            }
        }
    }
}
