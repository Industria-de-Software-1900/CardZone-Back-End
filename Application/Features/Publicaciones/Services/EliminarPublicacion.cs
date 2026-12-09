using Application.Common.Interfaces;
using Application.Features.Publicaciones.Interfaces;

namespace Application.Features.Publicaciones.Services;

public class EliminarPublicacion : IEliminarPublicacion
{
    private readonly IObtenedorPublicacionPropia _obtenedor;
    private readonly IPedidoReadRepository _pedidoRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public EliminarPublicacion(
        IObtenedorPublicacionPropia obtenedor,
        IPedidoReadRepository pedidoRepository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _obtenedor = obtenedor;
        _pedidoRepository = pedidoRepository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task EjecutarAsync(Guid publicacionId, CancellationToken cancellationToken = default)
    {
        var publicacion = await _obtenedor.ObtenerAsync(publicacionId, cancellationToken);
        await PedidoEnCurso.ValidarSinPedidoAsync(_pedidoRepository, publicacionId, "eliminar", cancellationToken);

        publicacion.Eliminar(_timeProvider.GetUtcNow());

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
