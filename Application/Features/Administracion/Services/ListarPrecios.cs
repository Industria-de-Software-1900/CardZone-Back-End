using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using CardZone.Contracts.Administracion;

namespace Application.Features.Administracion.Services;

/// <summary>HU-15.5: precio vigente e historial de cada clave (los programados a futuro aparecen como tal).</summary>
public class ListarPrecios : IListarPrecios
{
    private readonly IConfiguracionPrecioRepository _repository;
    private readonly TimeProvider _timeProvider;

    public ListarPrecios(IConfiguracionPrecioRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<PreciosResponse> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var ahora = _timeProvider.GetUtcNow();
        var registros = await _repository.ListarAsync(cancellationToken);

        var precios = registros
            .GroupBy(r => r.Clave)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => ArmarClave(g.Key, g.OrderByDescending(r => r.VigenteDesde).ToList(), ahora))
            .ToList();

        return new PreciosResponse(precios);
    }

    private static PrecioClaveDto ArmarClave(string clave, IReadOnlyList<RegistroPrecio> historial, DateTimeOffset ahora)
    {
        // El historial viene del más nuevo al más antiguo: el vigente es el primero que ya empezó.
        var vigente = historial.FirstOrDefault(r => r.VigenteDesde <= ahora);

        var filas = historial
            .Select(r => new PrecioRegistroDto(
                r.Monto,
                r.VigenteDesde,
                r.CreadoPor,
                r.VigenteDesde > ahora ? EstadosPrecio.Programado
                    : ReferenceEquals(r, vigente) ? EstadosPrecio.Vigente
                    : EstadosPrecio.Anterior))
            .ToList();

        return new PrecioClaveDto(
            clave,
            historial[0].Moneda,
            filas.FirstOrDefault(f => f.Estado == EstadosPrecio.Vigente),
            filas);
    }
}
