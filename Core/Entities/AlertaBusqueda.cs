using Core.Events;
using Core.Rules;

namespace Core.Entities;

/// <summary>
/// Búsqueda guardada por un usuario para avisarle cuando se publique algo que coincida (HU-03.4).
/// </summary>
public class AlertaBusqueda : BaseEntity
{
    public const int LongitudMaximaTexto = 120;

    public Guid UsuarioId { get; private set; }
    public string? Texto { get; private set; }
    public FiltrosAlerta Filtros { get; private set; } = FiltrosAlerta.Vacios;
    public decimal? PrecioMaximo { get; private set; }
    public bool Activa { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    private AlertaBusqueda() { }

    public static AlertaBusqueda Crear(
        Guid usuarioId,
        string? texto,
        decimal? precioMaximo,
        FiltrosAlerta? filtros,
        DateTimeOffset ahora)
    {
        var alerta = new AlertaBusqueda
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Activa = true,
            CreadoEn = ahora
        };

        alerta.AplicarCriterios(texto, precioMaximo, filtros);
        return alerta;
    }

    public void Actualizar(string? texto, decimal? precioMaximo, FiltrosAlerta? filtros, bool activa)
    {
        AplicarCriterios(texto, precioMaximo, filtros);
        Activa = activa;
    }

    public bool PerteneceA(Guid usuarioId) => UsuarioId == usuarioId;

    /// <summary>
    /// Una alerta coincide si está activa y cumple todos sus criterios:
    /// cada palabra del texto aparece en el título o la descripción (sin distinguir tildes ni mayúsculas),
    /// el precio no supera el máximo (una publicación sin precio no cumple un precio máximo),
    /// y la categoría y la ciudad, si se indicaron, son las mismas.
    /// </summary>
    public bool CoincideCon(PublicacionCreada publicacion)
    {
        if (!Activa)
            return false;

        return CoincideTexto(publicacion)
               && CoincidePrecio(publicacion.Precio)
               && CoincideCategoria(publicacion.CategoriaId)
               && CoincideCiudad(publicacion.Ciudad);
    }

    private void AplicarCriterios(string? texto, decimal? precioMaximo, FiltrosAlerta? filtros)
    {
        Texto = string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
        PrecioMaximo = precioMaximo;
        Filtros = filtros ?? FiltrosAlerta.Vacios;
    }

    private bool CoincideTexto(PublicacionCreada publicacion)
    {
        var palabras = TextoNormalizado.Palabras(Texto);
        if (palabras.Count == 0)
            return true;

        var contenido = TextoNormalizado.Normalizar($"{publicacion.Titulo} {publicacion.Descripcion}");
        return palabras.All(contenido.Contains);
    }

    private bool CoincidePrecio(decimal? precio) =>
        PrecioMaximo is null || (precio is not null && precio <= PrecioMaximo);

    private bool CoincideCategoria(short categoriaId) =>
        Filtros.CategoriaId is null || Filtros.CategoriaId == categoriaId;

    private bool CoincideCiudad(string ciudad) =>
        string.IsNullOrWhiteSpace(Filtros.Ciudad)
        || TextoNormalizado.Normalizar(Filtros.Ciudad) == TextoNormalizado.Normalizar(ciudad);
}
