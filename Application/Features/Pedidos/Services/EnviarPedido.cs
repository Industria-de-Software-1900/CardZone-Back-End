using Application.Common.Interfaces;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using FluentValidation;

namespace Application.Features.Pedidos.Services;

/// <summary>HU-05.2: el vendedor envía el pedido (con guía si es encomienda) o lo deja en el punto de entrega.</summary>
public class EnviarPedido : IEnviarPedido
{
    private readonly IValidator<EnviarPedidoRequest> _validator;
    private readonly IObtenedorPedido _obtenedor;
    private readonly IPedidoWriteRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public EnviarPedido(
        IValidator<EnviarPedidoRequest> validator,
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
        Guid pedidoId, EnviarPedidoRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var (pedido, vendedorId) = await _obtenedor.ObtenerComoVendedorAsync(pedidoId, cancellationToken);

        _repository.AgregarHistorial(
            pedido.MarcarEnviado(vendedorId, request.NumeroGuia, request.GuiaEnvioUrl, _timeProvider.GetUtcNow()));
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapeoEstadoPedido.ARespuesta(pedido);
    }
}
