namespace Application.Features.Notificaciones.DTOs;

/// <param name="Enlace">Ruta interna de la app (p. ej. /pedidos/{id}); null si no lleva a ningún lado.</param>
public record NotificacionDto(
    Guid Id,
    string Tipo,
    string Titulo,
    string Texto,
    string? Enlace,
    DateTimeOffset CreadaEn,
    DateTimeOffset? LeidaEn);

/// <summary>Filtros de GET /notificaciones.</summary>
public record ListarNotificacionesQuery
{
    public int Pagina { get; init; } = 1;
    public int TamanoPagina { get; init; } = 20;
    public bool SoloNoLeidas { get; init; }
}

public record ContadorNoLeidasResponse(int Cantidad);
