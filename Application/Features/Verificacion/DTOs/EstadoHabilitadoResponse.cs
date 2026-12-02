namespace Application.Features.Verificacion.DTOs;

public record EstadoHabilitadoResponse(
    bool Habilitado,
    string Mensaje
);