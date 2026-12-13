namespace Application.Features.Administracion.DTOs;

public record UsuarioAdminDto(
    Guid Id,
    string NombreUsuario,
    string Correo,
    string Ciudad,
    string Plan,
    IReadOnlyList<string> Roles,
    bool CorreoVerificado,
    bool TelefonoVerificado,
    bool IdentidadVerificada,
    DateTimeOffset FechaRegistro,
    DateTimeOffset? BloqueadoHasta);
