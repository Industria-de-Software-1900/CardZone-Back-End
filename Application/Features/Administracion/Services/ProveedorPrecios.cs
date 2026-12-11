using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using Core.Exceptions;

namespace Application.Features.Administracion.Services;

/// <summary>HU-15.5: lee de la base el precio vigente de una clave. La caché la agrega un decorator en Infrastructure.</summary>
public class ProveedorPrecios : IProveedorPrecios
{
    private readonly IConfiguracionPrecioRepository _repository;
    private readonly TimeProvider _timeProvider;

    public ProveedorPrecios(IConfiguracionPrecioRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<PrecioVigente> ObtenerPrecioVigenteAsync(string clave, CancellationToken cancellationToken = default)
    {
        return await _repository.ObtenerVigenteAsync(clave, _timeProvider.GetUtcNow(), cancellationToken)
            ?? throw new NotFoundException($"No hay un precio vigente para la clave '{clave}'.");
    }
}
