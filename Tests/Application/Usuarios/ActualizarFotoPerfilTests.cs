using Application.Common.Interfaces;
using Application.Features.Usuarios.Interfaces;
using Application.Features.Usuarios.Services;
using Application.Features.Usuarios.Validators;
using FluentAssertions;
using Moq;

namespace CardZone.Tests.Application.Usuarios;

/// <summary>CA7: la foto de perfil se procesa (512 px, EXIF, metadatos) y se guarda en perfiles/{usuarioId}.</summary>
public class ActualizarFotoPerfilTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000050");
    private const string FotoAnterior = "https://media.cardzone.hn/perfiles/a0000000-0000-0000-0000-000000000050/vieja.jpg";
    private const string FotoNueva = "https://media.cardzone.hn/perfiles/a0000000-0000-0000-0000-000000000050/nueva.webp";

    // Cabecera JPEG válida para el validador (12 bytes)
    private static readonly byte[] BytesJpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01];

    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IProcesadorImagenes> _procesadorMock = new();
    private readonly Mock<IAlmacenamientoArchivos> _almacenamientoMock = new();
    private readonly Mock<IPerfilUsuarioWriteService> _writeServiceMock = new();
    private readonly MemoryStream _procesada = new([1, 2, 3]);
    private readonly List<string> _llamadas = [];
    private readonly ActualizarFotoPerfil _useCase;

    public ActualizarFotoPerfilTests()
    {
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(UsuarioId);
        _writeServiceMock.Setup(w => w.ObtenerFotoActualAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(FotoAnterior);
        _writeServiceMock.Setup(w => w.ActualizarFotoUrlAsync(UsuarioId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => _llamadas.Add("bd"))
            .Returns(Task.CompletedTask);

        // El procesador convierte el JPEG de entrada en un WebP (simula cambio de extensión y content-type)
        _procesadorMock.Setup(p => p.ProcesarAsync(It.IsAny<Stream>(), It.IsAny<UsoImagen>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImagenProcesada(_procesada, "image/webp", ".webp"));

        _almacenamientoMock.Setup(a => a.SubirArchivoAsync(
                It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => _llamadas.Add("subir"))
            .ReturnsAsync(FotoNueva);
        _almacenamientoMock.Setup(a => a.EliminarArchivoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, CancellationToken>((url, _) => _llamadas.Add($"eliminar {url}"))
            .Returns(Task.CompletedTask);

        _useCase = new ActualizarFotoPerfil(
            _currentUserMock.Object, new ValidadorImagenPerfil(), _procesadorMock.Object,
            _almacenamientoMock.Object, _writeServiceMock.Object);
    }

    private Task EjecutarAsync() =>
        _useCase.EjecutarAsync(new MemoryStream(BytesJpeg), "Mi Foto.JPG", "image/jpeg", BytesJpeg.Length);

    [Fact]
    public async Task EjecutarAsync_ImagenValida_ProcesaComoPerfil()
    {
        await EjecutarAsync();

        _procesadorMock.Verify(p => p.ProcesarAsync(It.IsAny<Stream>(), UsoImagen.Perfil, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ImagenValida_SubeLaProcesadaEnPerfilesDelUsuarioConSuFormato()
    {
        await EjecutarAsync();

        _almacenamientoMock.Verify(a => a.SubirArchivoAsync(
            _procesada, "Mi Foto.webp", "image/webp", $"perfiles/{UsuarioId}", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConFotoAnterior_LaBorraDespuesDeGuardarLaNueva()
    {
        await EjecutarAsync();

        _llamadas.Should().Equal("subir", "bd", $"eliminar {FotoAnterior}");
        _writeServiceMock.Verify(w => w.ActualizarFotoUrlAsync(UsuarioId, FotoNueva, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinFotoAnterior_NoBorraNada()
    {
        _writeServiceMock.Setup(w => w.ObtenerFotoActualAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        await EjecutarAsync();

        _almacenamientoMock.Verify(a => a.EliminarArchivoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_FallaLaBd_BorraLaRecienSubidaYConservaLaAnterior()
    {
        _writeServiceMock.Setup(w => w.ActualizarFotoUrlAsync(UsuarioId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("BD caída"));

        var accion = EjecutarAsync;

        await accion.Should().ThrowAsync<InvalidOperationException>();
        _almacenamientoMock.Verify(a => a.EliminarArchivoAsync(FotoNueva, It.IsAny<CancellationToken>()), Times.Once);
        _almacenamientoMock.Verify(a => a.EliminarArchivoAsync(FotoAnterior, It.IsAny<CancellationToken>()), Times.Never);
    }
}
