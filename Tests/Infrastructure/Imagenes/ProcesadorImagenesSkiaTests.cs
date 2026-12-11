using System.Text;
using Application.Common.Interfaces;
using Application.Common.Options;
using Core.Exceptions;
using FluentAssertions;
using Infrastructure.Imagenes;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace CardZone.Tests.Infrastructure.Imagenes;

/// <summary>CA7: redimensionar a 512 px (perfil) / 1600 px (publicación), corregir EXIF y quitar metadatos.</summary>
public class ProcesadorImagenesSkiaTests
{
    private readonly ProcesadorImagenesSkia _procesador = new(Options.Create(new ProcesamientoImagenesOptions()));

    // Imagen con la esquina superior izquierda roja y el resto azul, para comprobar la orientación.
    private static byte[] CrearImagen(int ancho, int alto, SKEncodedImageFormat formato)
    {
        using var bitmap = new SKBitmap(ancho, alto);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.Blue);
            using var rojo = new SKPaint { Color = SKColors.Red };
            canvas.DrawRect(0, 0, ancho / 4f, alto / 4f, rojo);
        }

        using var salida = new MemoryStream();
        bitmap.Encode(salida, formato, 95).Should().BeTrue();
        return salida.ToArray();
    }

    /// <summary>Inserta tras el SOI un segmento APP1 EXIF mínimo con Orientation y un texto que debe desaparecer.</summary>
    private static byte[] ConExif(byte[] jpeg, ushort orientacion)
    {
        var software = Encoding.ASCII.GetBytes("CamaraSecreta\0"); // 14 bytes, va fuera del IFD
        var tiff = new List<byte>
        {
            0x49, 0x49, 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00, // little endian, IFD0 en el offset 8
            0x02, 0x00,                                     // 2 entradas
            0x12, 0x01, 0x03, 0x00, 0x01, 0x00, 0x00, 0x00, (byte)orientacion, 0x00, 0x00, 0x00, // Orientation
            0x31, 0x01, 0x02, 0x00, (byte)software.Length, 0x00, 0x00, 0x00, 0x26, 0x00, 0x00, 0x00, // Software -> offset 38
            0x00, 0x00, 0x00, 0x00                          // sin IFD siguiente
        };
        tiff.AddRange(software);

        var app1 = new List<byte> { 0xFF, 0xE1 };
        var largo = 2 + 6 + tiff.Count;
        app1.Add((byte)(largo >> 8));
        app1.Add((byte)(largo & 0xFF));
        app1.AddRange("Exif\0\0"u8.ToArray());
        app1.AddRange(tiff);

        return [.. jpeg[..2], .. app1, .. jpeg[2..]];
    }

    private static SKBitmap Decodificar(Stream contenido)
    {
        contenido.Position = 0;
        return SKBitmap.Decode(contenido) ?? throw new Xunit.Sdk.XunitException("La salida no es una imagen.");
    }

    private Task<ImagenProcesada> ProcesarAsync(byte[] bytes, UsoImagen uso = UsoImagen.Perfil) =>
        _procesador.ProcesarAsync(new MemoryStream(bytes), uso);

    // Redimensionado

    [Theory]
    [InlineData(2000, 1000, UsoImagen.Perfil, 512, 256)]
    [InlineData(1000, 2000, UsoImagen.Perfil, 256, 512)]
    [InlineData(2000, 1000, UsoImagen.Publicacion, 1600, 800)]
    public async Task ProcesarAsync_MasGrandeQueElLimite_ReduceElLadoMayorConservandoProporcion(
        int ancho, int alto, UsoImagen uso, int anchoEsperado, int altoEsperado)
    {
        await using var resultado = await ProcesarAsync(CrearImagen(ancho, alto, SKEncodedImageFormat.Png), uso);

        using var bitmap = Decodificar(resultado.Contenido);
        bitmap.Width.Should().Be(anchoEsperado);
        bitmap.Height.Should().Be(altoEsperado);
    }

    [Fact]
    public async Task ProcesarAsync_MasPequenaQueElLimite_NoLaAgranda()
    {
        await using var resultado = await ProcesarAsync(CrearImagen(300, 200, SKEncodedImageFormat.Png));

        using var bitmap = Decodificar(resultado.Contenido);
        bitmap.Width.Should().Be(300);
        bitmap.Height.Should().Be(200);
    }

    // EXIF

    [Fact]
    public async Task ProcesarAsync_JpegConOrientacion6_RotaLosPixelesYQuitaElExif()
    {
        // 400x200 con rojo arriba a la izquierda; Orientation=6 se ve girada 90° horario: 200x400 con rojo arriba a la derecha.
        var jpeg = ConExif(CrearImagen(400, 200, SKEncodedImageFormat.Jpeg), orientacion: 6);

        await using var resultado = await ProcesarAsync(jpeg);

        var bytes = ((MemoryStream)resultado.Contenido).ToArray();
        Encoding.ASCII.GetString(bytes).Should().NotContain("Exif").And.NotContain("CamaraSecreta");

        using (var codec = SKCodec.Create(new MemoryStream(bytes)))
            codec.EncodedOrigin.Should().Be(SKEncodedOrigin.TopLeft);

        using var bitmap = Decodificar(resultado.Contenido);
        bitmap.Width.Should().Be(200);
        bitmap.Height.Should().Be(400);
        EsRojo(bitmap.GetPixel(190, 10)).Should().BeTrue("la esquina roja queda arriba a la derecha");
        EsRojo(bitmap.GetPixel(10, 10)).Should().BeFalse();
    }

    [Theory]
    [InlineData(1, 10, 10)]    // sin cambios: rojo arriba a la izquierda
    [InlineData(3, 390, 190)]  // 180°: abajo a la derecha
    [InlineData(8, 10, 390)]   // 90° antihorario: abajo a la izquierda (imagen 200x400)
    public async Task ProcesarAsync_JpegConOrientacion_DejaLaEsquinaRojaDondeSeVe(ushort orientacion, int x, int y)
    {
        var jpeg = ConExif(CrearImagen(400, 200, SKEncodedImageFormat.Jpeg), orientacion);

        await using var resultado = await ProcesarAsync(jpeg);

        using var bitmap = Decodificar(resultado.Contenido);
        EsRojo(bitmap.GetPixel(x, y)).Should().BeTrue();
    }

    private static bool EsRojo(SKColor color) => color.Red > 180 && color.Blue < 90;

    // Formatos

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg, "image/jpeg", ".jpg")]
    [InlineData(SKEncodedImageFormat.Png, "image/png", ".png")]
    [InlineData(SKEncodedImageFormat.Webp, "image/webp", ".webp")]
    public async Task ProcesarAsync_ConservaElFormatoDeEntrada(SKEncodedImageFormat formato, string contentType, string extension)
    {
        await using var resultado = await ProcesarAsync(CrearImagen(100, 100, formato));

        resultado.ContentType.Should().Be(contentType);
        resultado.Extension.Should().Be(extension);
        using var codec = SKCodec.Create(new MemoryStream(((MemoryStream)resultado.Contenido).ToArray()));
        codec.EncodedFormat.Should().Be(formato);
    }

    [Fact]
    public async Task ProcesarAsync_ContenidoQueNoEsImagen_LanzaDomainException()
    {
        var accion = () => ProcesarAsync([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x01, 0x02, 0x03]);

        await accion.Should().ThrowAsync<DomainException>();
    }
}
