namespace Application.Features.Administracion.DTOs;

public record DestacadoConfirmadoResponse(
    Guid TransaccionId,
    string EstadoTransaccion,
    Guid DestacadoId,
    Guid PublicacionId,
    DateTimeOffset Inicio,
    DateTimeOffset Fin);
