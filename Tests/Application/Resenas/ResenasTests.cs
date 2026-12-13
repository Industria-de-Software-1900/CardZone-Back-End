using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Resenas.DTOs;
using Application.Features.Resenas.Interfaces;
using Application.Features.Resenas.Services;
using Application.Features.Resenas.Validators;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Resenas;

/// <summary>HU-08.1: calificar una transacción.</summary>
public class ResenasTests
{
    private static readonly Guid PedidoId = Guid.Parse("c0000000-0000-0000-0000-000000000001");
    private static readonly Guid CompradorId = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    private static readonly Guid VendedorId = Guid.Parse("a0000000-0000-0000-0000-000000000002");
    private static readonly Guid AjenoId = Guid.Parse("a0000000-0000-0000-0000-000000000003");
    private static readonly DateTimeOffset Ahora = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<IResenaRepository> _repo = new();
    private readonly Mock<IResumenCalificacionesService> _resumen = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly List<string> _orden = [];

    public ResenasTests()
    {
        _unitOfWork
            .Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<CancellationToken, Task>, CancellationToken>((op, ct) => op(ct));
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => _orden.Add("guardar")).ReturnsAsync(1);
        _resumen.Setup(r => r.RecalcularAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => _orden.Add("recalcular")).Returns(Task.CompletedTask);
    }

    private CalificarPedido Servicio(Guid autorId)
    {
        _currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(autorId);
        return new CalificarPedido(
            new CrearResenaRequestValidator(), _repo.Object, _resumen.Object,
            _unitOfWork.Object, _currentUser.Object, new FakeTimeProvider(Ahora));
    }

    private void ConPedido(string estado) =>
        _repo.Setup(r => r.ObtenerPedidoAsync(PedidoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Pedido { Id = PedidoId, CompradorId = CompradorId, VendedorId = VendedorId, Estado = estado });

    private void NoSeGuardoNada()
    {
        _repo.Verify(r => r.Agregar(It.IsAny<Resena>()), Times.Never);
        _resumen.Verify(r => r.RecalcularAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Calificar_CompradorEnPedidoCompletado_CalificaAlVendedorYRecalculaEnLaMismaTransaccion()
    {
        ConPedido(EstadosPedido.Completado);
        Resena? guardada = null;
        _repo.Setup(r => r.Agregar(It.IsAny<Resena>())).Callback<Resena>(r => guardada = r);

        var respuesta = await Servicio(CompradorId).CalificarAsync(new CrearResenaRequest(5, "  Excelente trato  "));

        guardada.Should().NotBeNull();
        guardada!.AutorId.Should().Be(CompradorId);
        guardada.CalificadoId.Should().Be(VendedorId);
        guardada.RolCalificado.Should().Be(RolesResena.Vendedor);
        guardada.Estrellas.Should().Be(5);
        guardada.Comentario.Should().Be("Excelente trato");
        guardada.CreadoEn.Should().Be(Ahora);
        respuesta.Id.Should().Be(guardada.Id);

        _resumen.Verify(r => r.RecalcularAsync(VendedorId, RolesResena.Vendedor, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()), Times.Once);
        _orden.Should().Equal("guardar", "recalcular"); // el resumen se calcula con la reseña ya guardada
    }

    [Fact]
    public async Task Calificar_VendedorEnPedidoCompletado_CalificaAlCompradorConRolComprador()
    {
        ConPedido(EstadosPedido.Completado);
        Resena? guardada = null;
        _repo.Setup(r => r.Agregar(It.IsAny<Resena>())).Callback<Resena>(r => guardada = r);

        await Servicio(VendedorId).CalificarAsync(new CrearResenaRequest(4, null));

        guardada!.CalificadoId.Should().Be(CompradorId);
        guardada.RolCalificado.Should().Be(RolesResena.Comprador);
        guardada.Comentario.Should().BeNull();
        _resumen.Verify(r => r.RecalcularAsync(CompradorId, RolesResena.Comprador, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(EstadosPedido.Pendiente)]
    [InlineData(EstadosPedido.Pagado)]
    [InlineData(EstadosPedido.Enviado)]
    [InlineData(EstadosPedido.Recibido)]
    [InlineData(EstadosPedido.Cancelado)]
    [InlineData(EstadosPedido.EnDisputa)]
    public async Task Calificar_PedidoNoCompletado_LanzaConflictoYNoGuarda(string estado)
    {
        ConPedido(estado);

        var accion = () => Servicio(CompradorId).CalificarAsync(new CrearResenaRequest(5, null));

        (await accion.Should().ThrowAsync<ConflictoEstadoException>())
            .Which.Codigo.Should().Be(ConflictoEstadoException.PedidoNoCompletado);
        NoSeGuardoNada();
    }

    [Fact]
    public async Task Calificar_ResenaDuplicadaDelMismoAutor_LanzaConflictoYNoGuarda()
    {
        ConPedido(EstadosPedido.Completado);
        _repo.Setup(r => r.ExisteAsync(PedidoId, CompradorId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var accion = () => Servicio(CompradorId).CalificarAsync(new CrearResenaRequest(5, null));

        (await accion.Should().ThrowAsync<ConflictoEstadoException>())
            .Which.Codigo.Should().Be(ConflictoEstadoException.ResenaDuplicada);
        NoSeGuardoNada();
    }

    [Fact]
    public async Task Calificar_ElOtroParticipante_PuedeCalificarAunqueLaContraparteYaLoHizo()
    {
        ConPedido(EstadosPedido.Completado);
        _repo.Setup(r => r.ExisteAsync(PedidoId, CompradorId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repo.Setup(r => r.ExisteAsync(PedidoId, VendedorId, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        await Servicio(VendedorId).CalificarAsync(new CrearResenaRequest(3, null));

        _repo.Verify(r => r.Agregar(It.Is<Resena>(x => x.AutorId == VendedorId)), Times.Once);
    }

    [Fact]
    public async Task Calificar_UsuarioQueNoParticipo_LanzaForbidden()
    {
        ConPedido(EstadosPedido.Completado);

        var accion = () => Servicio(AjenoId).CalificarAsync(new CrearResenaRequest(5, null));

        await accion.Should().ThrowAsync<ForbiddenException>();
        NoSeGuardoNada();
    }

    [Fact]
    public async Task Calificar_PedidoInexistente_LanzaNotFound()
    {
        _repo.Setup(r => r.ObtenerPedidoAsync(PedidoId, It.IsAny<CancellationToken>())).ReturnsAsync((Pedido?)null);

        var accion = () => Servicio(CompradorId).CalificarAsync(new CrearResenaRequest(5, null));

        await accion.Should().ThrowAsync<NotFoundException>();
        NoSeGuardoNada();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(-1)]
    public async Task Calificar_EstrellasFueraDeRango_LanzaValidacion(short estrellas)
    {
        var accion = () => Servicio(CompradorId).CalificarAsync(new CrearResenaRequest(estrellas, null));

        await accion.Should().ThrowAsync<ValidationException>();
        NoSeGuardoNada();
    }

    [Fact]
    public async Task Calificar_ComentarioMuyLargo_LanzaValidacion()
    {
        var accion = () => Servicio(CompradorId)
            .CalificarAsync(new CrearResenaRequest(5, new string('a', Resena.ComentarioMaximo + 1)));

        await accion.Should().ThrowAsync<ValidationException>();
    }

    // ---- Cálculo del promedio ----

    [Theory]
    [InlineData(5, 1, 5.00)]
    [InlineData(14, 3, 4.67)]   // 4.666… redondea a 4.67
    [InlineData(13, 3, 4.33)]
    [InlineData(9, 2, 4.50)]
    [InlineData(1, 8, 0.13)]    // 0.125 redondea hacia arriba
    public void Promedio_RedondeaADosDecimales(int suma, int cantidad, double esperado)
    {
        CalculoCalificaciones.Promedio(suma, cantidad).Should().Be((decimal)esperado);
    }

    [Fact]
    public void Promedio_SinResenas_EsNull()
    {
        CalculoCalificaciones.Promedio(0, 0).Should().BeNull();
    }

    // ---- Listado ----

    private ListarResenasUsuario Listador() => new(new ResenasQueryValidator(), _repo.Object);

    [Fact]
    public async Task Listar_UsuarioExistente_DevuelveLaPaginaFiltradaPorRol()
    {
        var query = new ResenasQuery { Rol = RolesResena.Vendedor, Pagina = 2, TamanoPagina = 10 };
        var esperado = new PaginadoResponse<ResenaDto>([], 2, 10, 0);
        _repo.Setup(r => r.ExisteUsuarioAsync(VendedorId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repo.Setup(r => r.ListarRecibidasAsync(VendedorId, query, It.IsAny<CancellationToken>())).ReturnsAsync(esperado);

        var resultado = await Listador().EjecutarAsync(VendedorId, query);

        resultado.Should().BeSameAs(esperado);
    }

    [Fact]
    public async Task Listar_UsuarioInexistente_LanzaNotFound()
    {
        var accion = () => Listador().EjecutarAsync(VendedorId, new ResenasQuery());

        await accion.Should().ThrowAsync<NotFoundException>();
    }

    [Theory]
    [InlineData("Admin", 1, 20)]
    [InlineData(null, 0, 20)]
    [InlineData(null, 1, 51)]
    public async Task Listar_ParametrosInvalidos_LanzaValidacion(string? rol, int pagina, int tamano)
    {
        var accion = () => Listador().EjecutarAsync(
            VendedorId, new ResenasQuery { Rol = rol, Pagina = pagina, TamanoPagina = tamano });

        await accion.Should().ThrowAsync<ValidationException>();
    }
}

internal static class CalificarPedidoExtensions
{
    // Los tests siempre califican el mismo pedido.
    public static Task<CrearResenaResponse> CalificarAsync(this CalificarPedido servicio, CrearResenaRequest request) =>
        servicio.EjecutarAsync(Guid.Parse("c0000000-0000-0000-0000-000000000001"), request);
}
