namespace HackMaster.Web.Tests.E2E;

/// <summary>
/// Clases con pruebas que miden tiempo. xUnit ejecuta varias clases a la vez, cada una con su navegador y
/// el 3D dibujado sin tarjeta gráfica: así la medida depende de lo que hagan las demás (F017 SC-003). Las
/// de este grupo van solas, de una en una, cuando han terminado las otras.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TimedTests
{
    public const string Name = "Miden tiempo";
}
