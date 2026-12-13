namespace Application.Features.Alertas.Interfaces;

public interface IEliminarAlerta
{
    Task EjecutarAsync(Guid alertaId, CancellationToken cancellationToken = default);
}
