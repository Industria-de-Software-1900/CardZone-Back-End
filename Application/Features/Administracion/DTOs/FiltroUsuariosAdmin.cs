namespace Application.Features.Administracion.DTOs;

/// <summary>Filtros de GET /admin/usuarios. Desde/Hasta aplican a la fecha de registro.</summary>
public class FiltroUsuariosAdmin : FiltroPaginadoAdmin
{
    /// <summary>Parte del nombre de usuario o del correo.</summary>
    public string? Texto { get; init; }
    public string? Rol { get; init; }
    public string? Plan { get; init; }
}
