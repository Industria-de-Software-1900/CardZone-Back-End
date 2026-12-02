namespace Application.Features.Verificacion.DTOs;

/// <summary>
/// Permite actualizar el telefono si el usuario aun no lo tiene
/// </summary>
public record  EnviarCodigoVerificacionRequest(
    string? Telefono = null
);