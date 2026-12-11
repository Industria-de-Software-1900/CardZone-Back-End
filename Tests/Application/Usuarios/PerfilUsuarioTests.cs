using System.Reflection;
using System.Text.Json;
using Application.Common.Interfaces;
using Application.Features.Usuarios.DTOs;
using Application.Features.Usuarios.Interfaces;
using Application.Features.Usuarios.Services;
using Application.Features.Usuarios.Validators;
using Core.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace CardZone.Tests.Application.Usuarios;

public class PerfilUsuarioTests
{
    private readonly Mock<IPerfilUsuarioReadRepository> _readRepoMock = new();
    private readonly Mock<IPerfilUsuarioWriteService> _writeServiceMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IAlmacenamientoArchivos> _almacenamientoMock = new();
    private readonly Mock<IProcesadorImagenes> _procesadorMock = new();

    [Fact]
    public async Task ObtenerPerfilPublico_NoDebeExponerDatosPrivadosEnDtoNiJson()
    {
        var otroUsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000004");
        var perfilEsperado = new PerfilPublicoResponse(
            Id: otroUsuarioId,
            NombreUsuario: "PokeMaster99",
            FotoUrl: "https://cdn.cardzone.hn/perfiles/poke.webp",
            Ciudad: "Tegucigalpa",
            Descripcion: "Coleccionista de Pokémon y One Piece desde 2010.",
            Plan: "Pro",
            FechaRegistro: DateTimeOffset.UtcNow.AddDays(-60),
            PromedioVendedor: 5.00m,
            PromedioComprador: null,
            VentasCompletadas: 1,
            CorreoVerificado: true,
            TelefonoVerificado: true,
            IdentidadVerificada: true,
            AnunciosActivos:
            [
                new AnuncioActivoResumenDto(
                    Guid.Parse("b0000000-0000-0000-0000-000000000001"),
                    "Charizard Holo Base Set",
                    3500.00m,
                    "Venta",
                    "NM",
                    "NM",
                    "Tegucigalpa",
                    "https://placehold.co/600x840/png",
                    DateTimeOffset.UtcNow.AddDays(-20))
            ]);

        _readRepoMock
            .Setup(r => r.ObtenerPerfilPublicoAsync(otroUsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(perfilEsperado);

        var useCase = new ObtenerPerfilPublico(_readRepoMock.Object);
        var resultado = await useCase.EjecutarAsync(otroUsuarioId);

        // 1. Verificación estructural: el contrato DTO no define propiedades sensibles
        var nombresPropiedades = typeof(PerfilPublicoResponse)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => p.Name.ToLowerInvariant())
            .ToList();

        nombresPropiedades.Should().NotContain(n =>
            n.Contains("email") || n.Contains("correo") && n != "correoverificado"
            || n.Contains("phone") || n.Contains("telefono") && n != "telefonoverificado"
            || n.Contains("documento") || n.Contains("password") || n.Contains("security"));

        // 2. Verificación del JSON serializado
        var json = JsonSerializer.Serialize(resultado).ToLowerInvariant();
        json.Should().NotContain("pokemaster@cardzone.test");
        json.Should().NotContain("9000-0004");
        json.Should().NotContain("documento_url");
        resultado.NombreUsuario.Should().Be("PokeMaster99");
        resultado.AnunciosActivos.Should().HaveCount(1);
    }

    [Fact]
    public async Task ActualizarPerfilPropio_DebeEditarSoloElUsuarioAutenticado()
    {
        var miUsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000006");
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(miUsuarioId);

        _writeServiceMock
            .Setup(w => w.ActualizarDatosBasicosAsync(
                miUsuarioId, "TCGMasterHN", "La Ceiba", "Intercambio cartas Yu-Gi-Oh!", It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, null));

        _readRepoMock
            .Setup(r => r.ObtenerPerfilPublicoAsync(miUsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PerfilPublicoResponse(
                miUsuarioId, "TCGMasterHN", null, "La Ceiba", "Intercambio cartas Yu-Gi-Oh!",
                "Gratis", DateTimeOffset.UtcNow.AddDays(-30), null, 5.00m, 0,
                true, true, false, []));

        var useCase = new ActualizarPerfilPropio(
            _currentUserMock.Object,
            _writeServiceMock.Object,
            _readRepoMock.Object,
            new ActualizarPerfilRequestValidator());

        var resultado = await useCase.EjecutarAsync(
            new ActualizarPerfilRequest("TCGMasterHN", "La Ceiba", "Intercambio cartas Yu-Gi-Oh!"));

        resultado.Id.Should().Be(miUsuarioId);
        resultado.NombreUsuario.Should().Be("TCGMasterHN");
        _writeServiceMock.Verify(w => w.ActualizarDatosBasicosAsync(
            miUsuarioId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ActualizarPerfilPropio_SinAutenticacion_DebeFallarConUnauthorized()
    {
        _currentUserMock
            .Setup(c => c.ObtenerUsuarioIdObligatorio())
            .Throws(new UnauthorizedAccessException());

        var useCase = new ActualizarPerfilPropio(
            _currentUserMock.Object,
            _writeServiceMock.Object,
            _readRepoMock.Object,
            new ActualizarPerfilRequestValidator());

        var act = () => useCase.EjecutarAsync(
            new ActualizarPerfilRequest("NuevoNombre", "Tegucigalpa", null));

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _writeServiceMock.Verify(w => w.ActualizarDatosBasicosAsync(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ActualizarFotoPerfil_ConPngValido_DebeSubirNuevaYReemplazarAnterior()
    {
        var miUsuarioId = Guid.NewGuid();
        var fotoAnterior = "https://cdn.cardzone.hn/perfiles/vieja.jpg";
        var fotoNueva = "https://cdn.cardzone.hn/perfiles/nueva.png";

        // Cabecera PNG válida de 12 bytes
        byte[] bytesPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
        await using var stream = new MemoryStream(bytesPng);

        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(miUsuarioId);
        _writeServiceMock.Setup(w => w.ObtenerFotoActualAsync(miUsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fotoAnterior);
        await using var procesada = new MemoryStream(bytesPng);
        _procesadorMock.Setup(p => p.ProcesarAsync(stream, UsoImagen.Perfil, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImagenProcesada(procesada, "image/png", ".png"));
        _almacenamientoMock.Setup(a => a.SubirArchivoAsync(
                procesada, "avatar.png", "image/png", $"perfiles/{miUsuarioId}", It.IsAny<CancellationToken>()))
            .ReturnsAsync(fotoNueva);

        var useCase = new ActualizarFotoPerfil(
            _currentUserMock.Object,
            new ValidadorImagenPerfil(),
            _procesadorMock.Object,
            _almacenamientoMock.Object,
            _writeServiceMock.Object);

        var respuesta = await useCase.EjecutarAsync(stream, "avatar.png", "image/png", bytesPng.Length);

        respuesta.FotoUrl.Should().Be(fotoNueva);
        _writeServiceMock.Verify(w => w.ActualizarFotoUrlAsync(miUsuarioId, fotoNueva, It.IsAny<CancellationToken>()), Times.Once);
        _almacenamientoMock.Verify(a => a.EliminarArchivoAsync(fotoAnterior, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("foto.gif", "image/gif", 1024)]
    [InlineData("foto.jpg", "image/jpeg", 6 * 1024 * 1024)] // > 5 MB
    public async Task ActualizarFotoPerfil_ConFormatoOTamanoInvalido_DebeRechazarAntesDeSubir(
        string archivo, string contentType, long tamano)
    {
        var miUsuarioId = Guid.NewGuid();
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(miUsuarioId);

        await using var stream = new MemoryStream(new byte[16]);
        var useCase = new ActualizarFotoPerfil(
            _currentUserMock.Object,
            new ValidadorImagenPerfil(),
            _procesadorMock.Object,
            _almacenamientoMock.Object,
            _writeServiceMock.Object);

        var act = () => useCase.EjecutarAsync(stream, archivo, contentType, tamano);

        await act.Should().ThrowAsync<DomainException>();
        _almacenamientoMock.Verify(a => a.SubirArchivoAsync(
            It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}