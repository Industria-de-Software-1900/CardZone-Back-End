using Application.Common.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Core.Exceptions;
using Core.Rules;

namespace Application.Features.Publicaciones.Services;

public class ObtenerPublicacionesSimilares : IObtenerPublicacionesSimilares
{
    public const int MaximoSimilares = 6;

    private readonly IDetallePublicacionRepository _repository;
    private readonly ICurrentUserService _currentUser;

    public ObtenerPublicacionesSimilares(IDetallePublicacionRepository repository, ICurrentUserService currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<PublicacionSimilarDto>> EjecutarAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        var criterio = await _repository.ObtenerCriterioSimilaresAsync(id, cancellationToken);

        if (criterio is null || !VisibilidadPublicacion.PuedeVer(criterio.Estado, criterio.VendedorId, _currentUser.UsuarioId))
            throw new NotFoundException($"No se encontró la publicación '{id}'.");

        // Categoría "Otro": no tiene juego ni plataforma con qué comparar.
        if (criterio.JuegoId is null && criterio.PlataformaId is null)
            return [];

        return await _repository.ListarSimilaresAsync(criterio, MaximoSimilares, cancellationToken);
    }
}
