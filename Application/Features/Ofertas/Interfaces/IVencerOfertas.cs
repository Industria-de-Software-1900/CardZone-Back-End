namespace Application.Features.Ofertas.Interfaces;

/// <summary>HU-07.2: marca Vencida las ofertas sin respuesta en 48 h. Devuelve cuántas.</summary>
public interface IVencerOfertas
{
    Task<int> EjecutarAsync(CancellationToken cancellationToken = default);
}
