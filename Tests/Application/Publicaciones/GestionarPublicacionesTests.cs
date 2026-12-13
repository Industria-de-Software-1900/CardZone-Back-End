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
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Publicaciones;

/// <summary>HU-02.4: editar, pausar, reactivar y eliminar con dueño, pedido en curso y persistencia.</summary>
public class GestionarPublicacionesTests
{
    private static readonly Guid DuenoId = Guid.Parse("a0000000-0000-0000-0000-000000000030");
    private static readonly Guid OtroUsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000031");
    private static readonly Guid PublicacionId = Guid.Parse("b0000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset Creada = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Ahora = new(2026, 12, 8, 15, 0, 0, TimeSpan.Zero);

    private readonly Mock<IPublicacionWriteRepository> _writeRepoMock = new();
    private readonly Mock<IPedidoReadRepository> _pedidoRepoMock = new();
    private readonly Mock<ICupoPublicacionesReadRepository> _cupoRepoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly FakeTimeProvider _tiempo = new(Ahora);
    private readonly Mock<IPublicadorEventos> _eventosMock = new();
    private readonly ObtenedorPublicacionPropia _obtenedor;
    private readonly EditarPublicacion _editar;
    private readonly PausarPublicacion _pausar;
    private readonly ReactivarPublicacion _reactivar;
    private readonly EliminarPublicacion _eliminar;

    public GestionarPublicacionesTests()
    {
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(DuenoId);
        _cupoRepoMock
            .Setup(r => r.ObtenerCupoAsync(DuenoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CupoPublicacionesDto(PlanUsuario.Gratis, 0));

        _obtenedor = new ObtenedorPublicacionPropia(_writeRepoMock.Object, _currentUserMock.Object);
        var catalogos = CatalogosDePrueba.CrearMock().Object;
        var validator = new EditarPublicacionRequestValidator(CatalogosDePrueba.DatosPublicacionValidator(catalogos));

        _editar = new EditarPublicacion(validator, _obtenedor, _pedidoRepoMock.Object, _writeRepoMock.Object,
            _unitOfWorkMock.Object, _tiempo);
        _pausar = new PausarPublicacion(_obtenedor, _unitOfWorkMock.Object, _tiempo);
        _reactivar = new ReactivarPublicacion(_obtenedor, _cupoRepoMock.Object, _unitOfWorkMock.Object, _tiempo, _eventosMock.Object);
        _eliminar = new EliminarPublicacion(_obtenedor, _pedidoRepoMock.Object, _unitOfWorkMock.Object, _tiempo);
    }

    private Publicacion Existente(string estado = EstadosPublicacion.Activa, Guid? vendedorId = null)
    {
        var publicacion = new Publicacion
        {
            Id = PublicacionId,
            VendedorId = vendedorId ?? DuenoId,
            CategoriaId = CatalogosDePrueba.CategoriaCartas,
            TipoCondicion = "Carta",
            Titulo = "Charizard",
            CondicionDeclarada = "LP",
            Precio = 1000m,
            Modalidad = ModalidadesPublicacion.Venta,
            MetodosPago = [MetodosPagoPublicacion.Efectivo],
            TipoEntrega = [TiposEntregaPublicacion.EnPersona],
            Ciudad = "Tegucigalpa",
            Estado = estado,
            CreadoEn = Creada,
            ActualizadoEn = Creada,
            DetalleTcg = new DetalleTcg
            {
                PublicacionId = PublicacionId, JuegoId = CatalogosDePrueba.JuegoPokemon,
                SetEdicion = "Base Set", Idioma = "Inglés"
            }
        };
        publicacion.Fotos.Add(Foto(1, false, "https://cdn.cardzone.hn/p/frente-v1.webp"));
        publicacion.Fotos.Add(Foto(2, true, "https://cdn.cardzone.hn/p/reverso-v1.webp"));
        publicacion.Fotos.Add(Foto(3, false, "https://cdn.cardzone.hn/p/detalle-v1.webp"));

        _writeRepoMock
            .Setup(r => r.ObtenerConDetalleAsync(PublicacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(publicacion);
        return publicacion;
    }

    private static FotoPublicacion Foto(short orden, bool esReverso, string url) => new()
    {
        Id = Guid.NewGuid(), PublicacionId = PublicacionId, Orden = orden, EsReverso = esReverso, Url = url
    };

    private void ConPedidoEnCurso() =>
        _pedidoRepoMock
            .Setup(r => r.TienePedidoEnCursoAsync(PublicacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

    private static EditarPublicacionRequest EdicionValida() => new(
        Titulo: "  Charizard Holo 1ra Edición ",
        Descripcion: "Con funda.",
        CategoriaId: CatalogosDePrueba.CategoriaCartas,
        CondicionDeclarada: "NM",
        DetalleTcg: new DetalleTcgRequest(CatalogosDePrueba.JuegoPokemon, "Base Set 1st", "Inglés", "4/102", Graduada: true),
        DetalleVideojuego: null,
        Fotos:
        [
            new("https://cdn.cardzone.hn/p/frente-v2.webp", 1, false),
            new("https://cdn.cardzone.hn/p/reverso-v2.webp", 2, true),
            new("https://cdn.cardzone.hn/p/esquina.webp", 4, false)
        ],
        Precio: 4200.50m,
        Modalidad: ModalidadesPublicacion.VentaTrade,
        MetodosPago: [MetodosPagoPublicacion.Transferencia],
        TipoEntrega: [TiposEntregaPublicacion.Encomienda],
        CostoEnvio: 100m,
        Ciudad: "San Pedro Sula");

    private void VerificarNoGuardo() =>
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);

    // Dueño / existencia (todas las operaciones comparten ObtenedorPublicacionPropia)

    public static TheoryData<string> Operaciones => new() { "editar", "pausar", "reactivar", "eliminar" };

    private Task Ejecutar(string operacion) => operacion switch
    {
        "editar" => _editar.EjecutarAsync(PublicacionId, EdicionValida()),
        "pausar" => _pausar.EjecutarAsync(PublicacionId),
        "reactivar" => _reactivar.EjecutarAsync(PublicacionId),
        "eliminar" => _eliminar.EjecutarAsync(PublicacionId),
        _ => throw new ArgumentOutOfRangeException(nameof(operacion))
    };

    [Theory]
    [MemberData(nameof(Operaciones))]
    public async Task EjecutarAsync_PublicacionDeOtroUsuario_LanzaForbiddenSinGuardar(string operacion)
    {
        var publicacion = Existente(EstadosPublicacion.Pausada, vendedorId: OtroUsuarioId);

        var accion = () => Ejecutar(operacion);

        await accion.Should().ThrowAsync<ForbiddenException>();
        publicacion.Estado.Should().Be(EstadosPublicacion.Pausada);
        publicacion.EliminadoEn.Should().BeNull();
        VerificarNoGuardo();
    }

    [Theory]
    [MemberData(nameof(Operaciones))]
    public async Task EjecutarAsync_PublicacionInexistente_LanzaNotFound(string operacion)
    {
        var accion = () => Ejecutar(operacion);

        await accion.Should().ThrowAsync<NotFoundException>();
        VerificarNoGuardo();
    }

    [Theory]
    [MemberData(nameof(Operaciones))]
    public async Task EjecutarAsync_PublicacionEliminadaDeOtroUsuario_LanzaNotFoundAntesQueForbidden(string operacion)
    {
        var publicacion = Existente(vendedorId: OtroUsuarioId);
        publicacion.EliminadoEn = Creada;

        var accion = () => Ejecutar(operacion);

        await accion.Should().ThrowAsync<NotFoundException>();
    }

    // Pausar / reactivar

    [Fact]
    public async Task Pausar_ActivaPropia_GuardaPausada()
    {
        var publicacion = Existente(EstadosPublicacion.Activa);

        await _pausar.EjecutarAsync(PublicacionId);

        publicacion.Estado.Should().Be(EstadosPublicacion.Pausada);
        publicacion.ActualizadoEn.Should().Be(Ahora);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Pausar_YaPausada_LanzaEstadoInvalidoSinGuardar()
    {
        Existente(EstadosPublicacion.Pausada);

        var accion = () => _pausar.EjecutarAsync(PublicacionId);

        (await accion.Should().ThrowAsync<ConflictoEstadoException>())
            .Which.Codigo.Should().Be(ConflictoEstadoException.EstadoInvalido);
        VerificarNoGuardo();
    }

    [Fact]
    public async Task Reactivar_PausadaConCupo_GuardaActiva()
    {
        var publicacion = Existente(EstadosPublicacion.Pausada);

        await _reactivar.EjecutarAsync(PublicacionId);

        publicacion.Estado.Should().Be(EstadosPublicacion.Activa);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _eventosMock.Verify(e => e.PublicarAsync(
            new PublicacionActivada(PublicacionId, DuenoId, publicacion.Titulo, Ahora),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Reactivar_PlanGratisConDosActivas_LanzaLimitePlanSinGuardar()
    {
        var publicacion = Existente(EstadosPublicacion.Pausada);
        _cupoRepoMock
            .Setup(r => r.ObtenerCupoAsync(DuenoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CupoPublicacionesDto(PlanUsuario.Gratis, 2));

        var accion = () => _reactivar.EjecutarAsync(PublicacionId);

        (await accion.Should().ThrowAsync<ReglaNegocioException>())
            .Which.Codigo.Should().Be("LIMITE_PLAN");
        publicacion.Estado.Should().Be(EstadosPublicacion.Pausada);
        VerificarNoGuardo();
        _eventosMock.Verify(e => e.PublicarAsync(It.IsAny<PublicacionActivada>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // Eliminar

    [Fact]
    public async Task Eliminar_SinPedidoEnCurso_MarcaBorradoLogicoYGuarda()
    {
        var publicacion = Existente();

        await _eliminar.EjecutarAsync(PublicacionId);

        publicacion.EliminadoEn.Should().Be(Ahora);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Eliminar_ConPedidoEnCurso_LanzaPedidoEnCursoSinGuardar()
    {
        var publicacion = Existente();
        ConPedidoEnCurso();

        var accion = () => _eliminar.EjecutarAsync(PublicacionId);

        (await accion.Should().ThrowAsync<ConflictoEstadoException>())
            .Which.Codigo.Should().Be(ConflictoEstadoException.PedidoEnCurso);
        publicacion.EliminadoEn.Should().BeNull();
        VerificarNoGuardo();
    }

    // Editar

    [Fact]
    public async Task Editar_DatosValidos_ActualizaDatosPrecioDetalleYFotos()
    {
        var publicacion = Existente(EstadosPublicacion.Pausada);
        var fotoFrente = publicacion.Fotos.Single(f => f.Orden == 1);
        var fotoOrden3 = publicacion.Fotos.Single(f => f.Orden == 3);
        FotoPublicacion? agregada = null;
        _writeRepoMock.Setup(r => r.AgregarFoto(It.IsAny<FotoPublicacion>())).Callback<FotoPublicacion>(f => agregada = f);

        await _editar.EjecutarAsync(PublicacionId, EdicionValida());

        publicacion.Should().BeEquivalentTo(new
        {
            Titulo = "Charizard Holo 1ra Edición",
            CondicionDeclarada = "NM",
            Precio = 4200.50m,
            Modalidad = ModalidadesPublicacion.VentaTrade,
            CostoEnvio = 100m,
            Ciudad = "San Pedro Sula",
            Estado = EstadosPublicacion.Pausada,
            CreadoEn = Creada,
            ActualizadoEn = Ahora
        }, o => o.ExcludingMissingMembers());
        publicacion.MetodosPago.Should().Equal(MetodosPagoPublicacion.Transferencia);
        publicacion.DetalleTcg.Should().BeEquivalentTo(new { SetEdicion = "Base Set 1st", NumeroCarta = "4/102", Graduada = true });

        fotoFrente.Url.Should().Be("https://cdn.cardzone.hn/p/frente-v2.webp");
        _writeRepoMock.Verify(r => r.EliminarFoto(fotoOrden3), Times.Once);
        _writeRepoMock.Verify(r => r.EliminarFoto(It.IsAny<FotoPublicacion>()), Times.Once);
        agregada.Should().BeEquivalentTo(new { PublicacionId, Orden = (short)4, EsReverso = false, Url = "https://cdn.cardzone.hn/p/esquina.webp" });
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Editar_ConPedidoEnCurso_LanzaPedidoEnCursoSinCambios()
    {
        var publicacion = Existente();
        ConPedidoEnCurso();

        var accion = () => _editar.EjecutarAsync(PublicacionId, EdicionValida());

        (await accion.Should().ThrowAsync<ConflictoEstadoException>())
            .Which.Codigo.Should().Be(ConflictoEstadoException.PedidoEnCurso);
        publicacion.Precio.Should().Be(1000m);
        VerificarNoGuardo();
    }

    [Fact]
    public async Task Editar_Vendida_LanzaEstadoInvalido()
    {
        Existente(EstadosPublicacion.Vendida);

        var accion = () => _editar.EjecutarAsync(PublicacionId, EdicionValida());

        (await accion.Should().ThrowAsync<ConflictoEstadoException>())
            .Which.Codigo.Should().Be(ConflictoEstadoException.EstadoInvalido);
        VerificarNoGuardo();
    }

    [Fact]
    public async Task Editar_CambioDeCategoria_LanzaValidationEnCategoriaId()
    {
        Existente();
        var request = EdicionValida() with
        {
            CategoriaId = CatalogosDePrueba.CategoriaVideojuegos,
            CondicionDeclarada = "CIB",
            DetalleTcg = null,
            DetalleVideojuego = new DetalleVideojuegoRequest(CatalogosDePrueba.PlataformaSnes, "NTSC-U", null)
        };

        var accion = () => _editar.EjecutarAsync(PublicacionId, request);

        (await accion.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.PropertyName == "CategoriaId");
        VerificarNoGuardo();
    }

    [Fact]
    public async Task Editar_SinFotoReverso_LanzaValidationSinConsultarPublicacion()
    {
        var request = EdicionValida() with { Fotos = [new("https://cdn.cardzone.hn/p/frente.webp", 1, false)] };

        var accion = () => _editar.EjecutarAsync(PublicacionId, request);

        await accion.Should().ThrowAsync<ValidationException>();
        _writeRepoMock.Verify(r => r.ObtenerConDetalleAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
