using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Verificaciones.DTOs;
using Application.Features.Verificaciones.Interfaces;
using FluentValidation;

namespace Application.Features.Verificaciones.Services;

/// <summary>HU-04.2: cola del verificador (pendientes y las que él tiene en revisión).</summary>
public class ListarVerificacionesPendientes : IListarVerificacionesPendientes
{
    private readonly IVerificacionesReadRepository _repository;
    private readonly ICurrentUserService _currentUser;
    private readonly IValidator<ListarVerificacionesPendientesQuery> _validator;

    public ListarVerificacionesPendientes(
        IVerificacionesReadRepository repository,
        ICurrentUserService currentUser,
        IValidator<ListarVerificacionesPendientesQuery> validator)
    {
        _repository = repository;
        _currentUser = currentUser;
        _validator = validator;
    }

    public async Task<PaginadoResponse<VerificacionPendienteDto>> EjecutarAsync(
        ListarVerificacionesPendientesQuery query,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);
        var verificadorId = _currentUser.ObtenerUsuarioIdObligatorio();
        return await _repository.ListarPendientesAsync(verificadorId, query, cancellationToken);
    }
}
