using Application.Common.Interfaces;
using Application.Features.Resenas.DTOs;
using Application.Features.Resenas.Interfaces;
using Core.Entities;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Resenas.Services;

public class CalificarPedido : ICalificarPedido
{
    private readonly IValidator<CrearResenaRequest> _validator;
    private readonly IResenaRepository _repository;
    private readonly IResumenCalificacionesService _resumen;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;

    public CalificarPedido(
        IValidator<CrearResenaRequest> validator,
        IResenaRepository repository,
        IResumenCalificacionesService resumen,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        TimeProvider timeProvider)
    {
        _validator = validator;
        _repository = repository;
        _resumen = resumen;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<CrearResenaResponse> EjecutarAsync(
        Guid pedidoId, CrearResenaRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var autorId = _currentUser.ObtenerUsuarioIdObligatorio();

        Resena? resena = null;

        // La reseña y el resumen del calificado se guardan juntos: o quedan ambos o ninguno.
        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var pedido = await _repository.ObtenerPedidoAsync(pedidoId, ct)
                ?? throw new NotFoundException($"No se encontró el pedido '{pedidoId}'.");

            resena = Resena.Crear(pedido, autorId, request.Estrellas, request.Comentario, _timeProvider.GetUtcNow());

            if (await _repository.ExisteAsync(pedidoId, autorId, ct))
            {
                throw new ConflictoEstadoException(
                    ConflictoEstadoException.ResenaDuplicada,
                    "Ya calificaste este pedido.");
            }

            _repository.Agregar(resena);
            await _unitOfWork.SaveChangesAsync(ct);

            await _resumen.RecalcularAsync(resena.CalificadoId, resena.RolCalificado, ct);
        }, cancellationToken);

        return new CrearResenaResponse(
            resena!.Id, resena.PedidoId, resena.CalificadoId, resena.RolCalificado,
            resena.Estrellas, resena.Comentario, resena.CreadoEn);
    }
}
