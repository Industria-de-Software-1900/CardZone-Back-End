using System;

namespace Application.Features.Verificacion.DTOs;

public record EstadoContactoUsuario(
    Guid UsuarioId,
    string Email,
    bool CorreoVerificado,
    string? Telefono,
    bool TelefonoVerificado
);