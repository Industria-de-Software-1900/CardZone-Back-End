using Application.Features.Bloqueos.Interfaces;
using Core.Rules;

namespace Application.Features.Bloqueos.Services;

public class VerificadorBloqueo : IVerificadorBloqueo
{
    private readonly IBloqueoRepository _repository;

    public VerificadorBloqueo(IBloqueoRepository repository)
    {
        _repository = repository;
    }

    public async Task ValidarSinBloqueoAsync(Guid usuarioA, Guid usuarioB, CancellationToken cancellationToken = default)
    {
        if (await _repository.ExisteEntreAsync(usuarioA, usuarioB, cancellationToken))
            throw BloqueoUsuarios.Error();
    }
}
