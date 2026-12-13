namespace Application.Features.Mensajes.Interfaces;

/// <summary>HU-07.3: palabras activas de palabra_riesgo, ya normalizadas con DetectorRiesgo.Normalizar.</summary>
public interface IPalabrasRiesgoProvider
{
    Task<IReadOnlyList<string>> ObtenerActivasAsync(CancellationToken cancellationToken = default);
}
