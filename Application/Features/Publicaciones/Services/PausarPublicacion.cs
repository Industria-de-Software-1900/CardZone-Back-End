using Application.Common.Interfaces;
using Application.Features.Publicaciones.Interfaces;

namespace Application.Features.Publicaciones.Services;

public class PausarPublicacion : IPausarPublicacion
{
    private readonly IObtenedorPublicacionPropia _obtenedor;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public PausarPublicacion(IObtenedorPublicacionPropia obtenedor, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    {
        _obtenedor = obtenedor;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task EjecutarAsync(Guid publicacionId, CancellationToken cancellationToken = default)
    {
        var publicacion = await _obtenedor.ObtenerAsync(publicacionId, cancellationToken);

        publicacion.Pausar(_timeProvider.GetUtcNow());

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
