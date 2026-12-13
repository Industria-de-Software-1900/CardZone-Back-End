using Application.Common.Interfaces;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using FluentValidation;

namespace Application.Features.Pedidos.Services;

/// <summary>HU-05.2: cancela un pedido Pendiente o Pagado y devuelve la publicación a Activa.</summary>
public class CancelarPedido : ICancelarPedido
{
    private readonly IValidator<CancelarPedidoRequest> _validator;
    private readonly IObtenedorPedido _obtenedor;
    private readonly IPedidoWriteRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CancelarPedido(
        IValidator<CancelarPedidoRequest> validator,
        IObtenedorPedido obtenedor,
        IPedidoWriteRepository repository,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _validator = validator;
        _obtenedor = obtenedor;
        _repository = repository;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<EstadoPedidoResponse> EjecutarAsync(
        Guid pedidoId, CancelarPedidoRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var (pedido, usuarioId) = await _obtenedor.ObtenerComoParticipanteAsync(pedidoId, cancellationToken);

        var ahora = _timeProvider.GetUtcNow();
        _repository.AgregarHistorial(pedido.Cancelar(usuarioId, request.Motivo, ahora));

        var publicacion = await _repository.ObtenerPublicacionAsync(pedido.PublicacionId, cancellationToken);
        publicacion?.LiberarReserva(ahora);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapeoEstadoPedido.ARespuesta(pedido);
    }
}
