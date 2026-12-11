using Application.Common.Interfaces;

namespace CardZone.Tests.Fakes;

/// <summary>Almacenamiento falso en memoria: guarda bytes, content-type y carpeta por URL.</summary>
public sealed class AlmacenamientoArchivosEnMemoria : IAlmacenamientoArchivos
{
    public const string UrlBase = "https://almacenamiento.test";

    private readonly Dictionary<string, ArchivoGuardado> _archivos = new();
    private int _subidas;

    /// <summary>Si se indica, la subida número N (empezando en 1) lanza una excepción.</summary>
    public int? FallarEnSubida { get; set; }

    public IReadOnlyDictionary<string, ArchivoGuardado> Archivos => _archivos;
    public List<string> Eliminados { get; } = [];

    public async Task<string> SubirArchivoAsync(
        Stream contenido, string nombreArchivo, string contentType, string carpetaDestino,
        CancellationToken cancellationToken = default)
    {
        _subidas++;
        if (_subidas == FallarEnSubida)
            throw new IOException($"Fallo simulado en la subida {_subidas}.");

        using var copia = new MemoryStream();
        await contenido.CopyToAsync(copia, cancellationToken);

        var url = $"{UrlBase}/{carpetaDestino}/{Guid.NewGuid()}{Path.GetExtension(nombreArchivo)}";
        _archivos[url] = new ArchivoGuardado(copia.ToArray(), contentType, carpetaDestino, nombreArchivo);
        return url;
    }

    public Task EliminarArchivoAsync(string url, CancellationToken cancellationToken = default)
    {
        _archivos.Remove(url);
        Eliminados.Add(url);
        return Task.CompletedTask;
    }

    public sealed record ArchivoGuardado(byte[] Bytes, string ContentType, string Carpeta, string NombreArchivo);
}
