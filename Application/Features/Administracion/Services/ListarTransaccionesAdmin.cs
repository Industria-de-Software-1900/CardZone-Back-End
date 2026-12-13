using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using FluentValidation;

namespace Application.Features.Administracion.Services;

/// <summary>HU-15.1: Transacciones con quien paga, más recientes primero.</summary>
public class ListarTransaccionesAdmin : IListarTransaccionesAdmin
{
    private readonly IValidator<FiltroTransaccionesAdmin> _validator;
    private readonly ITransaccionesAdminReadRepository _repository;

    public ListarTransaccionesAdmin(IValidator<FiltroTransaccionesAdmin> validator, ITransaccionesAdminReadRepository repository)
    {
        _validator = validator;
        _repository = repository;
    }

    public async Task<PaginadoResponse<TransaccionAdminDto>> EjecutarAsync(
        FiltroTransaccionesAdmin filtro, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(filtro, cancellationToken);
        return await _repository.ListarAsync(filtro, cancellationToken);
    }
}
