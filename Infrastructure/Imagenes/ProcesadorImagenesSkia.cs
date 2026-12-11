using Application.Common.Interfaces;
using Application.Common.Options;
using Core.Exceptions;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace Infrastructure.Imagenes;

/// <summary>
/// IProcesadorImagenes con SkiaSharp (MIT): orienta según EXIF, redimensiona sin agrandar y recodifica en el
/// mismo formato. Skia no copia EXIF/IPTC/XMP al codificar, así que la salida queda sin esos metadatos.
/// </summary>
public class ProcesadorImagenesSkia : IProcesadorImagenes
{
    private const int CalidadCompresion = 85;

    /// <summary>Protección contra "bombas" de descompresión: un archivo pequeño que decodifica a millones de píxeles.</summary>
    private const long PixelesMaximos = 40_000_000;

    private static readonly SKSamplingOptions Muestreo = new(SKCubicResampler.Mitchell);

    private readonly ProcesamientoImagenesOptions _options;

    public ProcesadorImagenesSkia(IOptions<ProcesamientoImagenesOptions> options)
    {
        _options = options.Value;
    }

    public Task<ImagenProcesada> ProcesarAsync(
        Stream contenido,
        UsoImagen uso,
        CancellationToken cancellationToken = default)
    {
        if (contenido.CanSeek)
            contenido.Position = 0;

        using var datos = SKData.Create(contenido)
            ?? throw new DomainException("El archivo está dañado o no es una imagen válida.");
        using var codec = SKCodec.Create(datos)
            ?? throw new DomainException("El archivo está dañado o no es una imagen válida.");

        var (contentType, extension) = Salida(codec.EncodedFormat);

        if ((long)codec.Info.Width * codec.Info.Height > PixelesMaximos)
            throw new DomainException("La imagen tiene demasiados píxeles.");

        cancellationToken.ThrowIfCancellationRequested();

        using var decodificada = SKBitmap.Decode(codec)
            ?? throw new DomainException("El archivo está dañado o no es una imagen válida.");
        using var orientada = Orientar(decodificada, codec.EncodedOrigin);
        using var final = Redimensionar(orientada, LadoMaximo(uso));

        var salida = new MemoryStream();
        if (!final.Encode(salida, codec.EncodedFormat, CalidadCompresion))
            throw new InvalidOperationException($"SkiaSharp no pudo codificar la imagen como {codec.EncodedFormat}.");
        salida.Position = 0;

        return Task.FromResult(new ImagenProcesada(salida, contentType, extension));
    }

    private int LadoMaximo(UsoImagen uso) => uso switch
    {
        UsoImagen.Perfil => _options.LadoMaximoPerfil,
        UsoImagen.Publicacion => _options.LadoMaximoPublicacion,
        _ => throw new ArgumentOutOfRangeException(nameof(uso), uso, "Uso de imagen no soportado.")
    };

    private static (string ContentType, string Extension) Salida(SKEncodedImageFormat formato) => formato switch
    {
        SKEncodedImageFormat.Jpeg => ("image/jpeg", ".jpg"),
        SKEncodedImageFormat.Png => ("image/png", ".png"),
        SKEncodedImageFormat.Webp => ("image/webp", ".webp"),
        _ => throw new DomainException("Formato no permitido. Solo se aceptan imágenes JPG, PNG o WebP.")
    };

    /// <summary>Reduce para que el lado mayor sea como máximo ladoMaximo; nunca agranda.</summary>
    private static SKBitmap Redimensionar(SKBitmap origen, int ladoMaximo)
    {
        var ladoMayor = Math.Max(origen.Width, origen.Height);
        if (ladoMayor <= ladoMaximo)
            return origen.Copy();

        var escala = (double)ladoMaximo / ladoMayor;
        var ancho = Math.Max(1, (int)Math.Round(origen.Width * escala));
        var alto = Math.Max(1, (int)Math.Round(origen.Height * escala));

        return origen.Resize(origen.Info.WithSize(ancho, alto), Muestreo)
            ?? throw new InvalidOperationException("SkiaSharp no pudo redimensionar la imagen.");
    }

    /// <summary>
    /// Aplica la orientación EXIF a los píxeles. Cada caso mapea el punto (x, y) de la imagen de ancho W
    /// y alto H a su posición visible; las orientaciones 5 a 8 intercambian ancho y alto.
    /// </summary>
    private static SKBitmap Orientar(SKBitmap origen, SKEncodedOrigin orientacion)
    {
        if (orientacion == SKEncodedOrigin.TopLeft)
            return origen.Copy();

        var w = origen.Width;
        var h = origen.Height;
        var intercambia = orientacion is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

        var destino = new SKBitmap(origen.Info.WithSize(intercambia ? h : w, intercambia ? w : h));
        using var canvas = new SKCanvas(destino);

        switch (orientacion)
        {
            case SKEncodedOrigin.TopRight:    // 2: espejo horizontal        (W - x, y)
                canvas.Translate(w, 0);
                canvas.Scale(-1, 1);
                break;
            case SKEncodedOrigin.BottomRight: // 3: 180°                     (W - x, H - y)
                canvas.Translate(w, h);
                canvas.RotateDegrees(180);
                break;
            case SKEncodedOrigin.BottomLeft:  // 4: espejo vertical          (x, H - y)
                canvas.Translate(0, h);
                canvas.Scale(1, -1);
                break;
            case SKEncodedOrigin.LeftTop:     // 5: transpuesta              (y, x)
                canvas.Scale(-1, 1);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightTop:    // 6: 90° horario              (H - y, x)
                canvas.Translate(h, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightBottom: // 7: transversa               (H - y, W - x)
                canvas.Translate(h, w);
                canvas.Scale(-1, 1);
                canvas.RotateDegrees(-90);
                break;
            case SKEncodedOrigin.LeftBottom:  // 8: 90° antihorario          (y, W - x)
                canvas.Translate(0, w);
                canvas.RotateDegrees(-90);
                break;
        }

        using var imagen = SKImage.FromBitmap(origen);
        canvas.DrawImage(imagen, 0, 0, Muestreo);
        return destino;
    }
}
