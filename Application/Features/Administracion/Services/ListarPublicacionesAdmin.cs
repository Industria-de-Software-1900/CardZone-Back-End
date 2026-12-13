using Application.Common.DTOs;
using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using FluentValidation;

namespace Application.Features.Administracion.Services;

/// <summary>HU-15.1: Publicaciones con su vendedor, más recientes primero.</summary>
public class ListarPublicacionesAdmin : IListarPublicacionesAdmin
{
    private readonly IValidator<FiltroPublicacionesAdmin> _validator;
    private readonly IPublicacionesAdminReadRepository _repository;

    public ListarPublicacionesAdmin(IValidator<FiltroPublicacionesAdmin> validator, IPublicacionesAdminReadRepository repository)
    {
        _validator = validator;
        _repository = repository;
    }

    public async Task<PaginadoResponse<PublicacionAdminDto>> EjecutarAsync(
        FiltroPublicacionesAdmin filtro, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(filtro, cancellationToken);
        return await _repository.ListarAsync(filtro, cancellationToken);
    }
}
