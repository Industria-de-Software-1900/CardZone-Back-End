using Amazon.S3;
using Amazon.S3.Model;
using Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Storage;

/// <summary>
/// IAlmacenamientoArchivos sobre Cloudflare R2 (API compatible con S3).
/// Las claves quedan como {carpeta}/{guid}{ext} y la URL devuelta es {PublicBaseUrl}/{clave}.
/// </summary>
public class R2AlmacenamientoArchivos : IAlmacenamientoArchivos
{
    private readonly IAmazonS3 _s3;
    private readonly R2Options _options;
    private readonly ILogger<R2AlmacenamientoArchivos> _logger;

    public R2AlmacenamientoArchivos(
        IAmazonS3 s3,
        IOptions<R2Options> options,
        ILogger<R2AlmacenamientoArchivos> logger)
    {
        _s3 = s3;
        _options = options.Value;
        _logger = logger;
    }

    private string PrefijoPublico => $"{_options.PublicBaseUrl.TrimEnd('/')}/";

    public async Task<string> SubirArchivoAsync(
        Stream contenido,
        string nombreArchivo,
        string contentType,
        string carpetaDestino,
        CancellationToken cancellationToken = default)
    {
        var carpeta = carpetaDestino.Trim().Trim('/');
        var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
        var clave = $"{carpeta}/{Guid.NewGuid():N}{extension}";

        if (contenido.CanSeek)
            contenido.Position = 0;

        var request = new PutObjectRequest
        {
            BucketName = _options.Bucket,
            Key = clave,
            InputStream = contenido,
            ContentType = contentType,
            AutoCloseStream = false,
            // R2 no admite la firma de payload por chunks (STREAMING-AWS4-HMAC-SHA256-PAYLOAD).
            DisablePayloadSigning = true
        };

        await _s3.PutObjectAsync(request, cancellationToken);

        return PrefijoPublico + clave;
    }

    public async Task EliminarArchivoAsync(
        string urlArchivo,
        CancellationToken cancellationToken = default)
    {
        var clave = ExtraerClavePropia(urlArchivo);
        if (clave is null)
            return;

        try
        {
            await _s3.DeleteObjectAsync(new DeleteObjectRequest
            {
                BucketName = _options.Bucket,
                Key = clave
            }, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Mejor esfuerzo: el cambio principal ya se guardó; el objeto queda huérfano y se registra.
            _logger.LogWarning(ex, "No se pudo eliminar de R2 el objeto {Clave} del bucket {Bucket}.", clave, _options.Bucket);
        }
    }

    /// <summary>
    /// Devuelve la clave solo si la URL es de nuestro bucket público; null para URLs ajenas o sospechosas.
    /// </summary>
    private string? ExtraerClavePropia(string? urlArchivo)
    {
        if (string.IsNullOrWhiteSpace(urlArchivo)
            || !urlArchivo.StartsWith(PrefijoPublico, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var clave = urlArchivo[PrefijoPublico.Length..];
        var sospechosa = clave.Length == 0
            || clave.StartsWith('/')
            || clave.Contains('?')
            || clave.Contains('#')
            || clave.Split('/').Any(segmento => segmento is "" or "." or "..");

        return sospechosa ? null : clave;
    }
}
