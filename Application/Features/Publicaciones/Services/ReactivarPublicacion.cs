using Application.Common.Interfaces;
using Application.Features.Publicaciones.Interfaces;
using Core.Events;
using Core.Exceptions;

namespace Application.Features.Publicaciones.Services;

public class ReactivarPublicacion : IReactivarPublicacion
{
    private readonly IObtenedorPublicacionPropia _obtenedor;
    private readonly ICupoPublicacionesReadRepository _cupoRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly IPublicadorEventos _eventos;

    public ReactivarPublicacion(
        IObtenedorPublicacionPropia obtenedor,
        ICupoPublicacionesReadRepository cupoRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        IPublicadorEventos eventos)
    {
        _eventos = eventos;
        _obtenedor = obtenedor;
        _cupoRepository = cupoRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task EjecutarAsync(Guid publicacionId, CancellationToken cancellationToken = default)
    {
        var publicacion = await _obtenedor.ObtenerAsync(publicacionId, cancellationToken);
        var cupo = await _cupoRepository.ObtenerCupoAsync(publicacion.VendedorId, cancellationToken)
            ?? throw new UnauthorizedException("El usuario autenticado no existe.");

        var ahora = _timeProvider.GetUtcNow();
        publicacion.Reactivar(ahora, cupo.Plan, cupo.Activas);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // HU-03.4: volver a estar Activa dispara las alertas de búsqueda que coincidan.
        await _eventos.PublicarAsync(
            new PublicacionActivada(publicacion.Id, publicacion.VendedorId, publicacion.Titulo, ahora), cancellationToken);
    }
}
