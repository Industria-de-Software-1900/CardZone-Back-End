using Application.Common.Interfaces;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using Core.Entities;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Pedidos.Services;

/// <summary>
/// HU-05.1: crea el pedido y reserva la publicación (EnNegociacion) en una transacción. La publicación se
/// bloquea al leerla, así que de dos compras simultáneas una gana y la otra recibe 409. El total
/// (precio + costo de entrega) se calcula aquí, nunca se toma del cliente.
/// </summary>
public class CrearPedido : ICrearPedido
{
    private readonly IValidator<CrearPedidoRequest> _validator;
    private readonly IPedidoWriteRepository _repository;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CrearPedido(
        IValidator<CrearPedidoRequest> validator,
        IPedidoWriteRepository repository,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _validator = validator;
        _repository = repository;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public Task<PedidoCreadoResponse> EjecutarAsync(CrearPedidoRequest request, CancellationToken cancellationToken = default) =>
        CrearAsync(_currentUser.ObtenerUsuarioIdObligatorio(), request, oferta: null, cancellationToken);

    public Task<PedidoCreadoResponse> EjecutarDesdeOfertaAsync(
        Guid compradorId, CrearPedidoRequest request, OfertaAceptada oferta, CancellationToken cancellationToken = default) =>
        CrearAsync(compradorId, request, oferta, cancellationToken);

    private async Task<PedidoCreadoResponse> CrearAsync(
        Guid compradorId, CrearPedidoRequest request, OfertaAceptada? oferta, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        Pedido? pedido = null;
        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var publicacion = await _repository.BloquearPublicacionAsync(request.PublicacionId, ct)
                ?? throw new NotFoundException("No existe la publicación.");

            var ahora = _timeProvider.GetUtcNow();
            publicacion.ReservarParaCompra(compradorId, request.MetodoPago, request.TipoEntrega, ahora);

            pedido = Pedido.Crear(
                publicacion,
                compradorId,
                oferta?.Precio ?? publicacion.Precio!.Value,
                oferta?.OfertaId,
                request.MetodoPago,
                request.TipoEntrega,
                request.PuntoEncuentro,
                ahora);

            _repository.Agregar(pedido);
            _repository.AgregarHistorial(pedido.RegistrarCreacion());
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        return new PedidoCreadoResponse(
            pedido!.Id, pedido.PublicacionId, pedido.Estado, pedido.MetodoPago, pedido.TipoEntrega,
            pedido.PuntoEncuentro, pedido.Precio, pedido.CostoEntrega, pedido.TotalCalculado, pedido.CreadoEn);
    }
}
