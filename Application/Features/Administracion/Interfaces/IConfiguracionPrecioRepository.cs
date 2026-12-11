using Application.Features.Administracion.DTOs;
using Core.Entities;

namespace Application.Features.Administracion.Interfaces;

public interface IConfiguracionPrecioRepository
{
    /// <summary>Último precio con vigente_desde &lt;= ahora y la fecha del siguiente programado; null si no hay vigente.</summary>
    Task<PrecioVigente?> ObtenerVigenteAsync(string clave, DateTimeOffset ahora, CancellationToken cancellationToken = default);

    /// <summary>Todas las filas, ordenadas por clave y vigente_desde descendente.</summary>
    Task<IReadOnlyList<RegistroPrecio>> ListarAsync(CancellationToken cancellationToken = default);

    Task<bool> ExisteClaveAsync(string clave, CancellationToken cancellationToken = default);

    /// <summary>uq_configuracion_precio: no puede haber dos precios de la misma clave con la misma fecha.</summary>
    Task<bool> ExisteVigenciaAsync(string clave, DateTimeOffset vigenteDesde, CancellationToken cancellationToken = default);

    /// <summary>Agrega la fila al contexto; se guarda con IUnitOfWork.</summary>
    void Agregar(ConfiguracionPrecio precio);
}
