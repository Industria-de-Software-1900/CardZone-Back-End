namespace Application.Features.Usuarios.DTOs;

/// <summary>
/// Datos de la cuenta del usuario autenticado. PublicacionesActivasRestantes es null en el plan Pro (sin límite).
/// </summary>
public record MiCuentaResponse(
    Guid Id,
    string NombreUsuario,
    string Correo,
    string Plan,
    int PublicacionesActivas,
    int? PublicacionesActivasRestantes);
