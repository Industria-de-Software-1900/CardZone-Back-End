using Application.Common.Interfaces;
using Application.Features.Publicaciones.Interfaces;
using Core.Entities;
using Core.Exceptions;

namespace Application.Features.Publicaciones.Services;

public class ObtenedorPublicacionPropia : IObtenedorPublicacionPropia
{
    private readonly IPublicacionWriteRepository _writeRepository;
    private readonly ICurrentUserService _currentUser;

    public ObtenedorPublicacionPropia(IPublicacionWriteRepository writeRepository, ICurrentUserService currentUser)
    {
        _writeRepository = writeRepository;
        _currentUser = currentUser;
    }

    public async Task<Publicacion> ObtenerAsync(Guid publicacionId, CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var publicacion = await _writeRepository.ObtenerConDetalleAsync(publicacionId, cancellationToken);

        if (publicacion is null || publicacion.EstaEliminada())
            throw new NotFoundException($"No se encontró la publicación '{publicacionId}'.");

        if (!publicacion.PerteneceA(usuarioId))
            throw new ForbiddenException("Solo el dueño puede modificar esta publicación.");

        return publicacion;
    }
}
