using Application.Features.Administracion.DTOs;

namespace Application.Features.Administracion.Interfaces;

public interface IConfirmarTransaccionDestacado
{
    Task<DestacadoConfirmadoResponse> EjecutarAsync(Guid transaccionId, CancellationToken cancellationToken = default);
}
