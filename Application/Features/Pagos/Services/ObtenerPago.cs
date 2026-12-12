using Application.Common.Interfaces;
using Application.Features.Pagos.DTOs;
using Application.Features.Pagos.Interfaces;
using Core.Exceptions;

namespace Application.Features.Pagos.Services;

public class ObtenerPago : IObtenerPago
{
    private readonly IPagoReadRepository _readRepository;
    private readonly ICurrentUserService _currentUser;

    public ObtenerPago(IPagoReadRepository readRepository, ICurrentUserService currentUser)
    {
        _readRepository = readRepository;
        _currentUser = currentUser;
    }

    public async Task<PagoPedidoResponse> EjecutarAsync(Guid pedidoId, CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        var datos = await _readRepository.ObtenerAsync(pedidoId, cancellationToken)
            ?? throw new NotFoundException("El pedido no existe.");

        var rol = MapeoPago.RolDe(datos, usuarioId)
            ?? throw new ForbiddenException("No participas en este pedido.");

        return MapeoPago.AResponse(datos, rol);
    }
}
