using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using FluentValidation;

namespace Application.Features.Publicaciones.Services;

public class ListarMisPublicaciones : IListarMisPublicaciones
{
    private readonly IValidator<MisPublicacionesQuery> _validator;
    private readonly IMisPublicacionesReadRepository _readRepository;
    private readonly ICurrentUserService _currentUser;

    public ListarMisPublicaciones(
        IValidator<MisPublicacionesQuery> validator,
        IMisPublicacionesReadRepository readRepository,
        ICurrentUserService currentUser)
    {
        _validator = validator;
        _readRepository = readRepository;
        _currentUser = currentUser;
    }

    public async Task<PaginadoResponse<MiPublicacionResumenDto>> EjecutarAsync(
        MisPublicacionesQuery query,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(query, cancellationToken);

        var vendedorId = _currentUser.ObtenerUsuarioIdObligatorio();
        return await _readRepository.ListarAsync(vendedorId, query, cancellationToken);
    }
}
