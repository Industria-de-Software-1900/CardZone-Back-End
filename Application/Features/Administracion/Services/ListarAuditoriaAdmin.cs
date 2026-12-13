using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using FluentValidation;

namespace Application.Features.Administracion.Services;

/// <summary>HU-15.1: Acciones de administradores, más recientes primero.</summary>
public class ListarAuditoriaAdmin : IListarAuditoriaAdmin
{
    private readonly IValidator<FiltroAuditoriaAdmin> _validator;
    private readonly IAuditoriaAdminReadRepository _repository;

    public ListarAuditoriaAdmin(IValidator<FiltroAuditoriaAdmin> validator, IAuditoriaAdminReadRepository repository)
    {
        _validator = validator;
        _repository = repository;
    }

    public async Task<PaginadoResponse<AccionAdminDto>> EjecutarAsync(
        FiltroAuditoriaAdmin filtro, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(filtro, cancellationToken);
        return await _repository.ListarAsync(filtro, cancellationToken);
    }
}
