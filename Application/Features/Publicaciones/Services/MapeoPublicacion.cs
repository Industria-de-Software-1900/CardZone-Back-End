using Application.Features.Publicaciones.DTOs;
using Core.Entities;
using Core.Enums;

namespace Application.Features.Publicaciones.Services;

/// <summary>
/// Copia los datos del request a la entidad; compartido por crear y editar.
/// </summary>
internal static class MapeoPublicacion
{
    public static void AplicarDatosGenerales(Publicacion publicacion, IDatosPublicacion datos)
    {
        publicacion.Titulo = datos.Titulo.Trim();
        publicacion.Descripcion = TextoOpcional(datos.Descripcion);
        publicacion.CondicionDeclarada = datos.CondicionDeclarada;
        publicacion.Precio = datos.Precio;
        publicacion.Modalidad = datos.Modalidad;
        publicacion.MetodosPago = datos.MetodosPago?.ToArray() ?? [];
        publicacion.TipoEntrega = datos.TipoEntrega?.ToArray() ?? [];
        publicacion.CostoEnvio = datos.CostoEnvio;
        publicacion.Ciudad = datos.Ciudad.Trim();
    }

    /// <summary>
    /// Crea o actualiza el detalle según publicacion.TipoCondicion.
    /// </summary>
    public static void AplicarDetalle(Publicacion publicacion, IDatosPublicacion datos)
    {
        if (publicacion.TipoCondicion == nameof(TipoCategoria.Carta) && datos.DetalleTcg is { } tcg)
        {
            var detalle = publicacion.DetalleTcg ??= new DetalleTcg { PublicacionId = publicacion.Id };
            detalle.JuegoId = tcg.JuegoId;
            detalle.SetEdicion = tcg.SetEdicion.Trim();
            detalle.NumeroCarta = TextoOpcional(tcg.NumeroCarta);
            detalle.Idioma = tcg.Idioma;
            detalle.Graduada = tcg.Graduada;
        }
        else if (publicacion.TipoCondicion == nameof(TipoCategoria.Videojuego) && datos.DetalleVideojuego is { } videojuego)
        {
            var detalle = publicacion.DetalleVideojuego ??= new DetalleVideojuego { PublicacionId = publicacion.Id };
            detalle.PlataformaId = videojuego.PlataformaId;
            detalle.Region = videojuego.Region;
            detalle.ContenidoCaja = TextoOpcional(videojuego.ContenidoCaja);
        }
    }

    public static FotoPublicacion CrearFoto(Guid publicacionId, FotoPublicacionRequest foto) => new()
    {
        Id = Guid.NewGuid(),
        PublicacionId = publicacionId,
        Url = foto.Url,
        Orden = foto.Orden,
        EsReverso = foto.EsReverso
    };

    private static string? TextoOpcional(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}
