using Application.Common.Interfaces;
using Application.Features.Pedidos.Interfaces;
using Application.Features.Resenas.Interfaces;
using Core.Constants;
using Core.Entities;

namespace Application.Features.Pedidos.Services;

public class CompletadorPedido : ICompletadorPedido
{
    private readonly IPedidoWriteRepository _repository;
    private readonly IResumenCalificacionesService _resumenCalificaciones;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CompletadorPedido(
        IPedidoWriteRepository repository,
        IResumenCalificacionesService resumenCalificaciones,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _resumenCalificaciones = resumenCalificaciones;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task CompletarAsync(Pedido pedido, Guid? usuarioId, CancellationToken cancellationToken = default)
    {
        var ahora = _timeProvider.GetUtcNow();
        foreach (var historial in pedido.ConfirmarRecibido(usuarioId, ahora))
            _repository.AgregarHistorial(historial);

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var publicacion = await _repository.ObtenerPublicacionAsync(pedido.PublicacionId, ct);
            publicacion?.MarcarVendida(ahora);
            await _unitOfWork.SaveChangesAsync(ct);

            // Después de guardar: el conteo de ventas completadas ya incluye este pedido.
            await _resumenCalificaciones.RecalcularAsync(pedido.VendedorId, RolesResena.Vendedor, ct);
        }, cancellationToken);
    }
}
