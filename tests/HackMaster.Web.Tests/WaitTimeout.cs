using System.Runtime.CompilerServices;
using Bunit;

namespace HackMaster.Web.Tests;

/// <summary>
/// Espera máxima de <c>WaitForAssertion</c>. El segundo que trae bUnit no basta cuando el equipo de GitHub va cargado y
/// ha parado alguna publicación; las pruebas que pasan no tardan más, porque la espera acaba en cuanto se cumple.
/// </summary>
internal static class WaitTimeout
{
    [ModuleInitializer]
    internal static void Set() => BunitContext.DefaultWaitTimeout = TimeSpan.FromSeconds(10);
}
