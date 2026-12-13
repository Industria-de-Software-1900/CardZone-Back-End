namespace API.Authorization;

public static class PoliticasAutorizacion
{
    /// <summary>Rol Administrador o Super_Administrador (EP-15): todo /api/v1/admin.</summary>
    public const string SoloAdmin = "SoloAdmin";

    /// <summary>Rol Verificador (HU-04.2).</summary>
    public const string Verificador = "Verificador";
}
