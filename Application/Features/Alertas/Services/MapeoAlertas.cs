using Application.Features.Alertas.DTOs;
using Core.Entities;

namespace Application.Features.Alertas.Services;

internal static class MapeoAlertas
{
    public static AlertaDto ADto(AlertaBusqueda alerta)
    {
        var filtros = FiltrosAlerta.DesdeJson(alerta.Filtros);
        return new AlertaDto(
            alerta.Id,
            alerta.Texto,
            filtros.Categoria,
            filtros.Condicion ?? [],
            filtros.Ciudad,
            alerta.PrecioMaximo,
            alerta.Activa,
            alerta.CreadoEn);
    }
}
