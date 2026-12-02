namespace Application.Features.Verificacion.DTOs;

public record  ConfirmarCodigoVerificacionResponse
(
    string Canal,
    bool Verificado,
    bool CorreoVerificado,
    bool TelefonoVerificado,
    bool PuedePublicarYComprar
);
