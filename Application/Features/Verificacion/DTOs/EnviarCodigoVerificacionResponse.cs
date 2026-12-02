namespace Application.Features.Verificacion.DTOs;

public record  EnviarCodigoVerificacionResponse
(
    string Canal,
    string DestinoEnmascarado,
    DateTimeOffset ExpiraEn,
    int ReintentoDisponibleEnSegundos
);
