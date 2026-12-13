using Application.Common.Interfaces;
using Application.Features.Alertas.DTOs;
using Application.Features.Alertas.Interfaces;

namespace Application.Features.Alertas.Services;

/// <summary>HU-03.4: alertas de búsqueda del usuario autenticado.</summary>
public class ListarAlertas : IListarAlertas
{
    private readonly IAlertaBusquedaRepository _repository;
    private readonly ICurrentUserService _currentUser;

    public ListarAlertas(IAlertaBusquedaRepository repository, ICurrentUserService currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<AlertaDto>> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var alertas = await _repository.ListarAsync(_currentUser.ObtenerUsuarioIdObligatorio(), cancellationToken);
        return alertas.Select(MapeoAlertas.ADto).ToList();
    }
}
