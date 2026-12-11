using Application.Common.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Core.Exceptions;
using Core.Rules;

namespace Application.Features.Publicaciones.Services;

public class ObtenerDetallePublicacion : IObtenerDetallePublicacion
{
    private readonly IDetallePublicacionRepository _repository;
    private readonly ICurrentUserService _currentUser;

    public ObtenerDetallePublicacion(IDetallePublicacionRepository repository, ICurrentUserService currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<DetallePublicacionDto> EjecutarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var detalle = await _repository.ObtenerDetalleAsync(id, cancellationToken);
        var usuarioId = _currentUser.UsuarioId;

        // Misma respuesta para inexistente, eliminada o pausada ajena: no revela que existe.
        if (detalle is null || !VisibilidadPublicacion.PuedeVer(detalle.Estado, detalle.Vendedor.Id, usuarioId))
            throw new NotFoundException($"No se encontró la publicación '{id}'.");

        // Las vistas del dueño no inflan las estadísticas de destacados.
        if (usuarioId != detalle.Vendedor.Id)
        {
            await _repository.RegistrarVistaAsync(id, cancellationToken);
            detalle = detalle with { Vistas = detalle.Vistas + 1 };
        }

        return detalle;
    }
}
