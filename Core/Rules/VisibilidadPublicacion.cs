using Core.Constants;

namespace Core.Rules;

/// <summary>
/// HU-03.3: quién puede ver el detalle de un anuncio. Una pausada u oculta solo la ve su dueño.
/// La eliminada nunca se consulta (se filtra en el repositorio y responde 404).
/// </summary>
public static class VisibilidadPublicacion
{
    public static bool EsPublica(string estado) =>
        estado != EstadosPublicacion.Pausada && estado != EstadosPublicacion.Oculta;

    public static bool PuedeVer(string estado, Guid vendedorId, Guid? usuarioId) =>
        EsPublica(estado) || (usuarioId is { } id && id == vendedorId);
}
