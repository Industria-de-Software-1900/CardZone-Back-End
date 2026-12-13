using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Deseos.DTOs;
using Application.Features.Deseos.Interfaces;
using FluentValidation;

namespace Application.Features.Deseos.Services;

/// <summary>HU-03.4: lista de deseos del usuario autenticado, paginada.</summary>
public class ListarDeseos : IListarDeseos
{
    private readonly IListaDeseosReadRepository _repository;
    private readonly ICurrentUserService _currentUser;
    private readonly IValidator<ListarDeseosQuery> _validator;

    public ListarDeseos(
        IListaDeseosReadRepository repository,
        ICurrentUserService currentUser,
        IValidator<ListarDeseosQuery> validator)
    {
        _repository = repository;
        _currentUser = currentUser;
        _validator = validator;
    }

    public async Task<PaginadoResponse<DeseoDto>> EjecutarAsync(
        ListarDeseosQuery query,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        return await _repository.ListarAsync(usuarioId, query, cancellationToken);
    }
}
