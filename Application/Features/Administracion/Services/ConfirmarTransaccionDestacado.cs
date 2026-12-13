using Application.Common.Interfaces;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using Core.Exceptions;

namespace Application.Features.Administracion.Services;

/// <summary>
/// HU-15.1: un administrador confirma el pago de un destacado; el destacado se activa desde ahora por los
/// días de su paquete. Solo un destacado activo por publicación.
/// </summary>
public class ConfirmarTransaccionDestacado : IConfirmarTransaccionDestacado
{
    private readonly IDestacadoWriteRepository _repository;
    private readonly IContextoAuditoriaAdmin _auditoria;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public ConfirmarTransaccionDestacado(
        IDestacadoWriteRepository repository,
        IContextoAuditoriaAdmin auditoria,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _auditoria = auditoria;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<DestacadoConfirmadoResponse> EjecutarAsync(
        Guid transaccionId, CancellationToken cancellationToken = default)
    {
        var adminId = _currentUser.ObtenerUsuarioIdObligatorio();

        var transaccion = await _repository.ObtenerTransaccionAsync(transaccionId, cancellationToken)
            ?? throw new NotFoundException("No existe la transacción.");

        if (!transaccion.EsDestacado)
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.EstadoInvalido,
                $"Solo se confirman aquí los pagos de destacados; esta transacción es de {transaccion.Concepto}.");
        }

        var destacado = await _repository.ObtenerPorTransaccionAsync(transaccionId, cancellationToken)
            ?? throw new NotFoundException("La transacción no tiene un destacado asociado.");

        if (await _repository.ExisteActivoAsync(destacado.PublicacionId, cancellationToken))
        {
            throw new ConflictoEstadoException(
                ConflictoEstadoException.DestacadoActivo,
                "La publicación ya tiene un destacado activo; confirma este cuando termine.");
        }

        var antes = new { transaccion.Estado, EstadoDestacado = destacado.Estado };
        var ahora = _timeProvider.GetUtcNow();
        var dias = await _repository.ObtenerDiasPaqueteAsync(destacado.PaqueteId, cancellationToken);

        transaccion.ConfirmarPorAdministrador(adminId, ahora);
        destacado.Activar(ahora, dias);

        _auditoria.Detallar(
            transaccion.Id.ToString(),
            antes,
            new { transaccion.Estado, EstadoDestacado = destacado.Estado, destacado.Inicio, destacado.Fin });

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new DestacadoConfirmadoResponse(
            transaccion.Id, transaccion.Estado, destacado.Id, destacado.PublicacionId,
            destacado.Inicio!.Value, destacado.Fin!.Value);
    }
}
