using Application.Common.DTOs;
using Application.Features.Busqueda.DTOs;
using Application.Features.Busqueda.Interfaces;
using FluentValidation;

namespace Application.Features.Busqueda.Services;

public class BuscarPublicaciones : IBuscarPublicaciones
{
    private readonly IValidator<BuscarPublicacionesQuery> _validator;
    private readonly IBusquedaPublicacionesReadRepository _readRepository;

    public BuscarPublicaciones(
        IValidator<BuscarPublicacionesQuery> validator,
        IBusquedaPublicacionesReadRepository readRepository)
    {
        _validator = validator;
        _readRepository = readRepository;
    }

    public async Task<PaginadoResponse<ResultadoBusquedaDto>> EjecutarAsync(
        BuscarPublicacionesQuery query,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);

        return await _readRepository.BuscarAsync(Normalizar(query), cancellationToken);
    }

    /// <summary>
    /// Quita espacios, descarta textos vacíos y pasa la ciudad a minúsculas para compararla sin mayúsculas.
    /// </summary>
    private static BuscarPublicacionesQuery Normalizar(BuscarPublicacionesQuery query) => query with
    {
        Q = TextoOpcional(query.Q),
        Condicion = TextoOpcional(query.Condicion),
        Ciudad = TextoOpcional(query.Ciudad)?.ToLowerInvariant(),
        Orden = query.Orden.Trim().ToLowerInvariant()
    };

    private static string? TextoOpcional(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
