namespace Application.Features.Usuarios.DTOs;

/// <summary>
/// Datos de la cuenta del usuario autenticado. PublicacionesActivasRestantes es null en el plan Pro (sin límite).
/// FotoUrl es null si el usuario no ha subido foto de perfil.
/// </summary>
public record MiCuentaResponse(
    Guid Id,
    string NombreUsuario,
    string Correo,
    string? FotoUrl,
    string Plan,
    int PublicacionesActivas,
    int? PublicacionesActivasRestantes);
