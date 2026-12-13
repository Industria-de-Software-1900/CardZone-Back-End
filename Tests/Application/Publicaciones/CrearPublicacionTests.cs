using Application.Common.Interfaces;
using Application.Features.Publicaciones.DTOs;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Publicaciones.Services;
using Application.Features.Publicaciones.Validators;
using Core.Constants;
using Core.Entities;
using Core.Enums;
using Core.Events;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Publicaciones;

public class CrearPublicacionTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000010");
    private static readonly DateTimeOffset Ahora = new(2026, 12, 8, 15, 0, 0, TimeSpan.Zero);

    private readonly Mock<IPublicacionWriteRepository> _writeRepoMock = new();
    private readonly Mock<ICupoPublicacionesReadRepository> _cupoRepoMock = new();
    private readonly Mock<IIdentityService> _identityMock = new();
    private readonly Mock<IAsignadorRolesUsuario> _asignadorRolesMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IPublicadorEventos> _eventosMock = new();
    private readonly CrearPublicacion _useCase;
    private Publicacion? _publicacionGuardada;

    public CrearPublicacionTests()
    {
        var catalogos = CatalogosDePrueba.CrearMock().Object;
        var validator = new CrearPublicacionRequestValidator(CatalogosDePrueba.DatosPublicacionValidator(catalogos));

        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(UsuarioId);
        ConRoles(RolesUsuario.Comprador);
        ConCupo(PlanUsuario.Gratis, activas: 0);

        _unitOfWorkMock
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((op, ct) => op(ct));

        _writeRepoMock
            .Setup(r => r.Agregar(It.IsAny<Publicacion>()))
            .Callback<Publicacion>(p => _publicacionGuardada = p);

        _useCase = new CrearPublicacion(
            validator,
            catalogos,
            _writeRepoMock.Object,
            _cupoRepoMock.Object,
            _identityMock.Object,
            _asignadorRolesMock.Object,
            _unitOfWorkMock.Object,
            _currentUserMock.Object,
            new FakeTimeProvider(Ahora),
            _eventosMock.Object);
    }

    private Publicacion Guardada() =>
        _publicacionGuardada ?? throw new Xunit.Sdk.XunitException("No se llamó a IPublicacionWriteRepository.Agregar.");

    private void ConRoles(params string[] roles) =>
        _identityMock
            .Setup(i => i.ObtenerPorIdAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UsuarioAutenticadoDto(UsuarioId, "vendedor1", "vendedor1@cardzone.hn", roles));

    private void ConCupo(PlanUsuario plan, int activas) =>
        _cupoRepoMock
            .Setup(r => r.ObtenerCupoAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CupoPublicacionesDto(plan, activas));

    private static readonly IReadOnlyList<FotoPublicacionRequest> FotosValidas =
    [
        new("https://cdn.cardzone.hn/p/frente.webp", 1, false),
        new("https://cdn.cardzone.hn/p/reverso.webp", 2, true)
    ];

    private static CrearPublicacionRequest CartaValida() => new(
        Titulo: "Charizard Holo Base Set",
        Descripcion: "Carta original de 1999.",
        CategoriaId: CatalogosDePrueba.CategoriaCartas,
        CondicionDeclarada: "NM",
        DetalleTcg: new DetalleTcgRequest(CatalogosDePrueba.JuegoPokemon, "Base Set", "Inglés", "4/102", Graduada: true),
        DetalleVideojuego: null,
        Fotos: FotosValidas,
        Precio: 3500.00m,
        Modalidad: ModalidadesPublicacion.Venta,
        MetodosPago: [MetodosPagoPublicacion.Transferencia, MetodosPagoPublicacion.Efectivo],
        TipoEntrega: [TiposEntregaPublicacion.EnPersona],
        CostoEnvio: 0,
        Ciudad: "Tegucigalpa");

    private static CrearPublicacionRequest VideojuegoValido() => CartaValida() with
    {
        Titulo = "Super Mario World",
        CategoriaId = CatalogosDePrueba.CategoriaVideojuegos,
        CondicionDeclarada = "CIB",
        DetalleTcg = null,
        DetalleVideojuego = new DetalleVideojuegoRequest(CatalogosDePrueba.PlataformaSnes, "NTSC-U", "Caja y manual")
    };

    private async Task<IReadOnlyList<string>> PropiedadesConErrorAsync(CrearPublicacionRequest request)
    {
        var accion = () => _useCase.EjecutarAsync(request);
        var error = await accion.Should().ThrowAsync<ValidationException>();
        _writeRepoMock.Verify(r => r.Agregar(It.IsAny<Publicacion>()), Times.Never);
        return error.Which.Errors.Select(e => e.PropertyName).ToList();
    }

    [Fact]
    public async Task EjecutarAsync_CartaValida_GuardaPublicacionDetalleYFotosEnUnaTransaccion()
    {
        var response = await _useCase.EjecutarAsync(CartaValida());

        var publicacion = Guardada();
        response.Id.Should().Be(publicacion.Id).And.NotBe(Guid.Empty);
        publicacion.VendedorId.Should().Be(UsuarioId);
        publicacion.TipoCondicion.Should().Be("Carta");
        publicacion.Estado.Should().Be("Activa");
        publicacion.CreadoEn.Should().Be(Ahora);
        publicacion.ActualizadoEn.Should().Be(Ahora);
        publicacion.MetodosPago.Should().Equal("Transferencia", "Efectivo");
        publicacion.DetalleTcg.Should().BeEquivalentTo(new
        {
            PublicacionId = publicacion.Id,
            JuegoId = CatalogosDePrueba.JuegoPokemon,
            SetEdicion = "Base Set",
            Idioma = "Inglés",
            NumeroCarta = "4/102",
            Graduada = true
        });
        publicacion.DetalleVideojuego.Should().BeNull();
        publicacion.Fotos.Should().HaveCount(2)
            .And.OnlyContain(f => f.PublicacionId == publicacion.Id)
            .And.ContainSingle(f => f.EsReverso && f.Orden == 2);

        _unitOfWorkMock.Verify(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_VideojuegoValido_GuardaDetalleVideojuego()
    {
        await _useCase.EjecutarAsync(VideojuegoValido());

        var publicacion = Guardada();
        publicacion.TipoCondicion.Should().Be("Videojuego");
        publicacion.DetalleTcg.Should().BeNull();
        publicacion.DetalleVideojuego.Should().BeEquivalentTo(new
        {
            PlataformaId = CatalogosDePrueba.PlataformaSnes,
            Region = "NTSC-U",
            ContenidoCaja = "Caja y manual"
        });
    }

    [Fact]
    public async Task EjecutarAsync_UsuarioComprador_AgregaRolVendedorDentroDeLaTransaccion()
    {
        await _useCase.EjecutarAsync(CartaValida());

        _asignadorRolesMock.Verify(
            a => a.AgregarRolAsync(UsuarioId, RolesUsuario.Vendedor, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_UsuarioYaVendedor_NoAgregaRol()
    {
        ConRoles(RolesUsuario.Comprador, RolesUsuario.Vendedor);

        await _useCase.EjecutarAsync(CartaValida());

        _asignadorRolesMock.Verify(
            a => a.AgregarRolAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_SoloTradeSinPrecio_CreaPublicacion()
    {
        var request = CartaValida() with
        {
            Modalidad = ModalidadesPublicacion.Trade,
            Precio = null,
            MetodosPago = []
        };

        var response = await _useCase.EjecutarAsync(request);

        response.Id.Should().NotBe(Guid.Empty);
        Guardada().Precio.Should().BeNull();
        Guardada().MetodosPago.Should().BeEmpty();
    }

    [Theory]
    [InlineData(ModalidadesPublicacion.Venta)]
    [InlineData(ModalidadesPublicacion.VentaTrade)]
    public async Task EjecutarAsync_ModalidadConVentaSinPrecio_LanzaValidationException(string modalidad)
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with { Modalidad = modalidad, Precio = null });

        errores.Should().Contain(nameof(CrearPublicacionRequest.Precio));
    }

    [Fact]
    public async Task EjecutarAsync_SinFotos_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with { Fotos = [] });

        errores.Should().Contain(nameof(CrearPublicacionRequest.Fotos));
    }

    [Fact]
    public async Task EjecutarAsync_FotosNulas_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with { Fotos = null });

        errores.Should().Contain(nameof(CrearPublicacionRequest.Fotos));
    }

    [Fact]
    public async Task EjecutarAsync_SinFotoDeReverso_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with
        {
            Fotos = [new("https://cdn.cardzone.hn/p/1.webp", 1, false), new("https://cdn.cardzone.hn/p/2.webp", 2, false)]
        });

        errores.Should().Contain(nameof(CrearPublicacionRequest.Fotos));
    }

    [Fact]
    public async Task EjecutarAsync_SoloUnaFoto_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with
        {
            Fotos = [new("https://cdn.cardzone.hn/p/1.webp", 1, false)]
        });

        errores.Should().Contain(nameof(CrearPublicacionRequest.Fotos));
    }

    [Fact]
    public async Task EjecutarAsync_FotoUnoComoReverso_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with
        {
            Fotos = [new("https://cdn.cardzone.hn/p/1.webp", 1, true), new("https://cdn.cardzone.hn/p/2.webp", 2, false)]
        });

        errores.Should().Contain(nameof(CrearPublicacionRequest.Fotos));
    }

    [Fact]
    public async Task EjecutarAsync_CincoFotos_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with
        {
            Fotos =
            [
                new("https://cdn.cardzone.hn/p/1.webp", 1, false),
                new("https://cdn.cardzone.hn/p/2.webp", 2, true),
                new("https://cdn.cardzone.hn/p/3.webp", 3, false),
                new("https://cdn.cardzone.hn/p/4.webp", 4, false),
                new("https://cdn.cardzone.hn/p/5.webp", 4, false)
            ]
        });

        errores.Should().Contain(nameof(CrearPublicacionRequest.Fotos));
    }

    [Fact]
    public async Task EjecutarAsync_UrlDeFotoInvalida_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with
        {
            Fotos = [new("no-es-url", 1, false), new("https://cdn.cardzone.hn/p/2.webp", 2, true)]
        });

        errores.Should().Contain("Fotos[0].Url");
    }

    [Fact]
    public async Task EjecutarAsync_SinCategoria_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with { CategoriaId = 0 });

        errores.Should().Contain(nameof(CrearPublicacionRequest.CategoriaId));
    }

    [Fact]
    public async Task EjecutarAsync_SinCondicion_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with { CondicionDeclarada = "" });

        errores.Should().Contain(nameof(CrearPublicacionRequest.CondicionDeclarada));
    }

    [Fact]
    public async Task EjecutarAsync_VentaSinMetodosDePago_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with { MetodosPago = [] });

        errores.Should().Contain(nameof(CrearPublicacionRequest.MetodosPago));
    }

    [Fact]
    public async Task EjecutarAsync_MetodoDePagoFueraDelCheck_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with { MetodosPago = ["Bitcoin"] });

        errores.Should().Contain("MetodosPago[0]");
    }

    [Fact]
    public async Task EjecutarAsync_SinTipoEntrega_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with { TipoEntrega = [] });

        errores.Should().Contain(nameof(CrearPublicacionRequest.TipoEntrega));
    }

    [Fact]
    public async Task EjecutarAsync_ModalidadInvalida_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with { Modalidad = "Subasta" });

        errores.Should().Contain(nameof(CrearPublicacionRequest.Modalidad));
    }

    [Fact]
    public async Task EjecutarAsync_SinTituloNiCiudad_LanzaValidationException()
    {
        var errores = await PropiedadesConErrorAsync(CartaValida() with { Titulo = "", Ciudad = "" });

        errores.Should().Contain([nameof(CrearPublicacionRequest.Titulo), nameof(CrearPublicacionRequest.Ciudad)]);
    }

    // HU-02.5 Límite de publicaciones del plan Gratis

    [Fact]
    public async Task EjecutarAsync_PlanGratisConUnaActiva_PermiteLaSegunda()
    {
        ConCupo(PlanUsuario.Gratis, activas: 1);

        var response = await _useCase.EjecutarAsync(CartaValida());

        response.Id.Should().Be(Guardada().Id);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_PlanGratisConDosActivas_LanzaLimitePlanSinGuardarNiAsignarRol()
    {
        ConCupo(PlanUsuario.Gratis, activas: 2);

        var accion = () => _useCase.EjecutarAsync(CartaValida());

        var error = await accion.Should().ThrowAsync<ReglaNegocioException>();
        error.Which.Codigo.Should().Be(LimitePublicaciones.CodigoError);
        _writeRepoMock.Verify(r => r.Agregar(It.IsAny<Publicacion>()), Times.Never);
        _asignadorRolesMock.Verify(
            a => a.AgregarRolAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        _eventosMock.Verify(e => e.PublicarAsync(It.IsAny<PublicacionActivada>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_CartaValida_PublicaPublicacionActivadaParaLasAlertas()
    {
        var response = await _useCase.EjecutarAsync(CartaValida());

        var publicacion = Guardada();
        _eventosMock.Verify(e => e.PublicarAsync(
            new PublicacionActivada(response.Id, UsuarioId, publicacion.Titulo, Ahora),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_PlanProConCincoActivas_GuardaSinLimite()
    {
        ConCupo(PlanUsuario.Pro, activas: 5);

        await _useCase.EjecutarAsync(CartaValida());

        Guardada().VendedorId.Should().Be(UsuarioId);
    }
}
