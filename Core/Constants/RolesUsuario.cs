namespace Core.Constants;

/// <summary>Nombres de la tabla rol (02_seed_base.sql).</summary>
public static class RolesUsuario
{
    public const string Comprador = "Comprador";
    public const string Vendedor = "Vendedor";
    public const string Verificador = "Verificador";
    public const string Administrador = "Administrador";
    public const string SuperAdministrador = "Super_Administrador";

    public static readonly IReadOnlyList<string> Todos = [Comprador, Vendedor, Verificador, Administrador, SuperAdministrador];
}
