using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Common.Options;
using Application.Common.Validators;
using Application.Features.Publicaciones.Services;
using CardZone.Tests.Fakes;
using FluentAssertions;
using FluentValidation;
using Infrastructure.Imagenes;
using Microsoft.Extensions.Options;
using Moq;
using SkiaSharp;

namespace CardZone.Tests.Application.Publicaciones;

/// <summary>HU-02.2: subida de fotos del anuncio con almacenamiento falso en memoria y procesador real.</summary>
public class SubirFotosPublicacionTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000001");

    private readonly AlmacenamientoArchivosEnMemoria _almacenamiento = new();
    private readonly SubirFotosPublicacion _useCase;

    public SubirFotosPublicacionTests()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(UsuarioId);

        _useCase = new SubirFotosPublicacion(
            currentUser.Object,
            new ProcesadorImagenesSkia(Options.Create(new ProcesamientoImagenesOptions())),
            _almacenamiento);
    }

    private static readonly Dictionary<SKEncodedImageFormat, (string Extension, string ContentType)> Formatos = new()
    {
        [SKEncodedImageFormat.Jpeg] = (".jpg", "image/jpeg"),
        [SKEncodedImageFormat.Png] = (".png", "image/png"),
        [SKEncodedImageFormat.Webp] = (".webp", "image/webp")
    };

    private static ArchivoSubido CrearFoto(
        string nombre, int ancho = 200, int alto = 150, SKEncodedImageFormat formato = SKEncodedImageFormat.Jpeg)
    {
        using var bitmap = new SKBitmap(ancho, alto);
        using (var canvas = new SKCanvas(bitmap))
            canvas.Clear(SKColors.Teal);

        var salida = new MemoryStream();
        bitmap.Encode(salida, formato, 90).Should().BeTrue();
        salida.Position = 0;
        return new ArchivoSubido(salida, nombre, Formatos[formato].ContentType, salida.Length);
    }

    private static (int Ancho, int Alto) Dimensiones(byte[] bytes)
    {
        using var bitmap = SKBitmap.Decode(bytes) ?? throw new Xunit.Sdk.XunitException("No es una imagen.");
        return (bitmap.Width, bitmap.Height);
    }

    // ---------- CA1: hasta 4 archivos JPG/PNG/WebP ----------

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public async Task EjecutarAsync_EntreUnaYCuatroFotos_LasSubeEnLaCarpetaDelUsuario(int cantidad)
    {
        var archivos = Enumerable.Range(1, cantidad).Select(i => CrearFoto($"foto{i}.jpg")).ToList();

        var resultado = await _useCase.EjecutarAsync(archivos);

        resultado.Fotos.Should().HaveCount(cantidad);
        _almacenamiento.Archivos.Should().HaveCount(cantidad);
        _almacenamiento.Archivos.Values.Should().OnlyContain(a => a.Carpeta == $"publicaciones/{UsuarioId}");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public async Task EjecutarAsync_CantidadFueraDeRango_LanzaValidationExceptionSinSubir(int cantidad)
    {
        var archivos = Enumerable.Range(1, cantidad).Select(i => CrearFoto($"foto{i}.jpg")).ToList();

        var accion = () => _useCase.EjecutarAsync(archivos);

        (await accion.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.PropertyName == "Archivos");
        _almacenamiento.Archivos.Should().BeEmpty();
    }

    // ---------- CA2: redimensiona a máx. 1600 px de lado ----------

    [Fact]
    public async Task EjecutarAsync_FotoGrande_SeGuardaConLadoMayorDe1600()
    {
        var resultado = await _useCase.EjecutarAsync([CrearFoto("grande.jpg", 3000, 2000)]);

        var guardada = _almacenamiento.Archivos[resultado.Fotos[0].Url];
        var (ancho, alto) = Dimensiones(guardada.Bytes);
        ancho.Should().Be(1600);
        alto.Should().BeInRange(1066, 1067);
    }

    [Fact]
    public async Task EjecutarAsync_FotoPequena_NoSeAgranda()
    {
        var resultado = await _useCase.EjecutarAsync([CrearFoto("pequena.jpg", 800, 600)]);

        var guardada = _almacenamiento.Archivos[resultado.Fotos[0].Url];
        Dimensiones(guardada.Bytes).Should().Be((800, 600));
    }

    // ---------- CA3: URLs en el mismo orden ----------

    [Fact]
    public async Task EjecutarAsync_VariosFormatos_DevuelveLasUrlsEnElMismoOrden()
    {
        var archivos = new List<ArchivoSubido>
        {
            CrearFoto("primera.jpg", formato: SKEncodedImageFormat.Jpeg),
            CrearFoto("segunda.png", formato: SKEncodedImageFormat.Png),
            CrearFoto("tercera.webp", formato: SKEncodedImageFormat.Webp)
        };

        var resultado = await _useCase.EjecutarAsync(archivos);

        resultado.Fotos.Select(f => f.Orden).Should().Equal(1, 2, 3);
        resultado.Fotos[0].Url.Should().EndWith(".jpg");
        resultado.Fotos[1].Url.Should().EndWith(".png");
        resultado.Fotos[2].Url.Should().EndWith(".webp");

        var guardadas = resultado.Fotos.Select(f => _almacenamiento.Archivos[f.Url]).ToList();
        guardadas.Select(g => g.NombreArchivo).Should().Equal("primera.jpg", "segunda.png", "tercera.webp");
        guardadas.Select(g => g.ContentType).Should().Equal("image/jpeg", "image/png", "image/webp");
    }

    // ---------- CA4: tipo o tamaño inválido → 400 indicando el archivo ----------

    [Fact]
    public async Task EjecutarAsync_TipoInvalido_IndicaElArchivoYNoSubeNinguna()
    {
        var gif = new MemoryStream("GIF89a"u8.ToArray().Concat(new byte[50]).ToArray());
        var archivos = new List<ArchivoSubido>
        {
            CrearFoto("uno.jpg"),
            CrearFoto("dos.jpg"),
            new(gif, "animacion.gif", "image/gif", gif.Length)
        };

        var accion = () => _useCase.EjecutarAsync(archivos);

        var error = (await accion.Should().ThrowAsync<ValidationException>()).Which.Errors.Should().ContainSingle().Subject;
        error.PropertyName.Should().Be("Archivos[2]");
        error.ErrorMessage.Should().Contain("animacion.gif");
        _almacenamiento.Archivos.Should().BeEmpty();
    }

    [Fact]
    public async Task EjecutarAsync_TamanoMayorA5MB_IndicaElArchivoYNoSubeNinguna()
    {
        var foto = CrearFoto("enorme.jpg");
        var archivos = new List<ArchivoSubido>
        {
            foto with { TamanoBytes = ValidadorArchivoImagen.TamanoMaximoBytes + 1 },
            CrearFoto("normal.jpg")
        };

        var accion = () => _useCase.EjecutarAsync(archivos);

        var error = (await accion.Should().ThrowAsync<ValidationException>()).Which.Errors.Should().ContainSingle().Subject;
        error.PropertyName.Should().Be("Archivos[0]");
        error.ErrorMessage.Should().Contain("enorme.jpg");
        _almacenamiento.Archivos.Should().BeEmpty();
    }

    // ---------- Todo o nada ----------

    [Fact]
    public async Task EjecutarAsync_FallaLaTerceraSubida_BorraLasYaSubidasYPropagaElError()
    {
        _almacenamiento.FallarEnSubida = 3;
        var archivos = Enumerable.Range(1, 4).Select(i => CrearFoto($"foto{i}.jpg")).ToList();

        var accion = () => _useCase.EjecutarAsync(archivos);

        await accion.Should().ThrowAsync<IOException>();
        _almacenamiento.Eliminados.Should().HaveCount(2);
        _almacenamiento.Archivos.Should().BeEmpty();
    }
}
