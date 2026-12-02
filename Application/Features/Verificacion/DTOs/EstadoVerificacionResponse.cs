namespace Application.Features.Verificacion.DTOs;

public record EstadoVerificacionResponse(
    string EmailEnmascarado,
    bool CorreoVerificado,
    string? TelefonoEnmascarado,
    bool TelefonoVerificado,
    bool PuedePublicarYComprar
);
