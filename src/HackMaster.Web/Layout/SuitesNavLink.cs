using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace HackMaster.Web.Layout;

/// <summary>
/// Entrada «Conjuntos de habilidades» del menú: también se marca en los estilos de combate, que están
/// en esa página y conservan sus direcciones (F019).
/// </summary>
public sealed class SuitesNavLink : NavLink
{
    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    /// <inheritdoc />
    protected override bool ShouldMatch(string uriAbsolute)
    {
        if (base.ShouldMatch(uriAbsolute))
        {
            return true;
        }

        var path = Navigation.ToBaseRelativePath(uriAbsolute);
        return Routes.IsPage(path, "estilos") || path.StartsWith("estilos/", StringComparison.OrdinalIgnoreCase);
    }
}
