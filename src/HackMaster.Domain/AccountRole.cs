namespace HackMaster.Domain;

/// <summary>Rol de una cuenta (F015). Van de menos a más: cada uno puede lo mismo que el anterior y algo más.</summary>
public enum AccountRole
{
    Player,

    /// <summary>Ve, sin cambiarlas, las fichas que los jugadores comparten con él.</summary>
    Master,

    /// <summary>Invita, da roles y ve las dudas. Se fija en la configuración del servicio, no desde la aplicación.</summary>
    Admin,
}

/// <summary>Identificador (el que se guarda) y nombre en castellano de cada rol.</summary>
public static class AccountRoles
{
    public static string Id(AccountRole role) => role switch
    {
        AccountRole.Admin => "admin",
        AccountRole.Master => "master",
        _ => "player",
    };

    public static string Name(AccountRole role) => role switch
    {
        AccountRole.Admin => "Administrador",
        AccountRole.Master => "Máster",
        _ => "Jugador",
    };

    /// <summary>El rol de un identificador guardado; si falta o no se conoce, jugador, el que menos permite (FR-004).</summary>
    public static AccountRole Parse(string? id) => id switch
    {
        "admin" => AccountRole.Admin,
        "master" => AccountRole.Master,
        _ => AccountRole.Player,
    };
}
