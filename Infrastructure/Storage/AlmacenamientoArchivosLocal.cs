using System;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Application.Common.Interfaces;
namespace Infrastructure.Storage;

public class AlmacenamientoArchivosLocal : IAlmacenamientoArchivos
{
    private readonly IHostEnvironment _environment;
    private readonly AlmacenamientoOptions _options;

    public AlmacenamientoArchivosLocal(
        IHostEnvironment environment,
        IOptions<AlmacenamientoOptions> options)
    {
        _environment = environment;
        _options = options.Value;
    }

    public async Task<string> SubirArchivoAsync(
        Stream contenido,
        string nombreArchivo,
        string contentType,
        string carpetaDestino,
        CancellationToken cancellationToken = default)
    {
        var carpetaLimpia = carpetaDestino.Trim().Trim('/', '\\');
        var rutaBaseUploads = ObtenerRutaBaseUploads();
        var rutaCarpetaDestino = Path.Combine(rutaBaseUploads, carpetaLimpia);

        Directory.CreateDirectory(rutaCarpetaDestino);

        var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
        var nombreUnico = $"{Guid.NewGuid():N}{extension}";
        var rutaFisicaCompleta = Path.Combine(rutaCarpetaDestino, nombreUnico);

        if (contenido.CanSeek)
        {
            contenido.Position = 0;
        }

        await using var fileStream = new FileStream(
            rutaFisicaCompleta,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await contenido.CopyToAsync(fileStream, cancellationToken);

        var baseUrl = _options.PublicBaseUrl.TrimEnd('/');
        var subcarpeta = _options.SubcarpetaPublica.Trim('/');

        return $"{baseUrl}/{subcarpeta}/{carpetaLimpia}/{nombreUnico}";
    }

    public Task EliminarArchivoAsync(
        string urlArchivo,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(urlArchivo))
        {
            return Task.CompletedTask;
        }

        var prefijoPublico = $"/{_options.SubcarpetaPublica.Trim('/')}/";
        string rutaRelativa;

        if (Uri.TryCreate(urlArchivo, UriKind.Absolute, out var uri))
        {
            // Si es una URL externa (ej. placehold.co del seed), no intenta borrarla localmente
            if (!uri.AbsolutePath.StartsWith(prefijoPublico, StringComparison.OrdinalIgnoreCase))
            {
                return Task.CompletedTask;
            }

            rutaRelativa = uri.AbsolutePath[prefijoPublico.Length..];
        }
        else if (urlArchivo.StartsWith(prefijoPublico, StringComparison.OrdinalIgnoreCase))
        {
            rutaRelativa = urlArchivo[prefijoPublico.Length..];
        }
        else
        {
            return Task.CompletedTask;
        }

        var rutaBaseUploads = Path.GetFullPath(ObtenerRutaBaseUploads());
        var rutaFisica = Path.GetFullPath(Path.Combine(
            rutaBaseUploads,
            rutaRelativa.Replace('/', Path.DirectorySeparatorChar)));

        // Protección contra path traversal
        if (rutaFisica.StartsWith(rutaBaseUploads, StringComparison.OrdinalIgnoreCase)
            && File.Exists(rutaFisica))
        {
            File.Delete(rutaFisica);
        }

        return Task.CompletedTask;
    }

    private string ObtenerRutaBaseUploads()
    {
        return Path.Combine(
            _environment.ContentRootPath,
            _options.CarpetaRaizWeb,
            _options.SubcarpetaPublica);
    }
}
