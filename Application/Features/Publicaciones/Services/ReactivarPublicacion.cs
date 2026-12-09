using Application.Common.Interfaces;
using Application.Features.Publicaciones.Interfaces;
using Core.Exceptions;

namespace Application.Features.Publicaciones.Services;

public class ReactivarPublicacion : IReactivarPublicacion
{
    private readonly IObtenedorPublicacionPropia _obtenedor;
    private readonly ICupoPublicacionesReadRepository _cupoRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ReactivarPublicacion(
        IObtenedorPublicacionPropia obtenedor,
        ICupoPublicacionesReadRepository cupoRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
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

        publicacion.Reactivar(_timeProvider.GetUtcNow(), cupo.Plan, cupo.Activas);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
