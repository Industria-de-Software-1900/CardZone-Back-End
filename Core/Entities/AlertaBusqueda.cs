using Core.Exceptions;

namespace Core.Entities;

/// <summary>
/// Tabla alerta_busqueda (HU-03.4): avisa al usuario cuando se activa una publicación que coincide.
/// Filtros es el jsonb con categoria (código), condicion (lista) y ciudad; los ausentes no filtran.
/// </summary>
public class AlertaBusqueda
{
    public const int LongitudMaximaTexto = 120;

    private AlertaBusqueda() { }

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string? Texto { get; private set; }
    public string Filtros { get; private set; } = "{}";
    public decimal? PrecioMaximo { get; private set; }
    public bool Activa { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    public static AlertaBusqueda Crear(
        Guid usuarioId,
        string? texto,
        string filtrosJson,
        decimal? precioMaximo,
        DateTimeOffset ahora)
    {
        if (precioMaximo is <= 0)
            throw new DomainException("El precio máximo debe ser mayor a 0.");

        return new AlertaBusqueda
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Texto = string.IsNullOrWhiteSpace(texto) ? null : texto.Trim(),
            Filtros = string.IsNullOrWhiteSpace(filtrosJson) ? "{}" : filtrosJson,
            PrecioMaximo = precioMaximo,
            Activa = true,
            CreadoEn = ahora
        };
    }

    public void CambiarActiva(bool activa) => Activa = activa;
}
