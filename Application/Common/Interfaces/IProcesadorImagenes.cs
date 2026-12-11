namespace Application.Common.Interfaces;

/// <summary>
/// Para qué se usa la imagen: define el lado máximo al redimensionar.
/// </summary>
public enum UsoImagen
{
    Perfil,
    Publicacion
}

/// <summary>
/// Imagen lista para guardar: redimensionada, orientada según EXIF y sin metadatos.
/// Extension incluye el punto (".jpg"). El llamador es dueño de Contenido y debe liberarlo.
/// </summary>
public sealed record ImagenProcesada(Stream Contenido, string ContentType, string Extension) : IAsyncDisposable
{
    public ValueTask DisposeAsync() => Contenido.DisposeAsync();
}

public interface IProcesadorImagenes
{
    /// <summary>
    /// Redimensiona sin agrandar al lado máximo del uso, corrige la orientación EXIF, quita metadatos
    /// y conserva el formato (JPEG, PNG o WebP). Lanza DomainException si el contenido no es una imagen válida.
    /// </summary>
    Task<ImagenProcesada> ProcesarAsync(Stream contenido, UsoImagen uso, CancellationToken cancellationToken = default);
}
