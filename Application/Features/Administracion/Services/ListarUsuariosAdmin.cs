using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using FluentValidation;

namespace Application.Features.Administracion.Services;

/// <summary>HU-15.1: Usuarios con sus roles, más recientes primero.</summary>
public class ListarUsuariosAdmin : IListarUsuariosAdmin
{
    private readonly IValidator<FiltroUsuariosAdmin> _validator;
    private readonly IUsuariosAdminReadRepository _repository;

    public ListarUsuariosAdmin(IValidator<FiltroUsuariosAdmin> validator, IUsuariosAdminReadRepository repository)
    {
        _validator = validator;
        _repository = repository;
    }

    public async Task<PaginadoResponse<UsuarioAdminDto>> EjecutarAsync(
        FiltroUsuariosAdmin filtro, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(filtro, cancellationToken);
        return await _repository.ListarAsync(filtro, cancellationToken);
    }
}
