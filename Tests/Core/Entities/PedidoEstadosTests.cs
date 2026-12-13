using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using FluentAssertions;

namespace CardZone.Tests.Core.Entities;

/// <summary>HU-05.2: cada transición válida e inválida de la máquina de estados del pedido.</summary>
public class PedidoEstadosTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid CompradorId = Guid.NewGuid();
    private static readonly Guid VendedorId = Guid.NewGuid();

    private static Pedido NuevoPedido(
        string estado,
        string metodo = MetodosPagoPublicacion.Transferencia,
        string entrega = TiposEntregaPublicacion.Encomienda) => new()
    {
        Id = Guid.NewGuid(),
        PublicacionId = Guid.NewGuid(),
        CompradorId = CompradorId,
        VendedorId = VendedorId,
        Estado = estado,
        MetodoPago = metodo,
        TipoEntrega = entrega,
        Precio = 1000m,
        CreadoEn = Ahora.AddDays(-2),
        ActualizadoEn = Ahora.AddDays(-2)
    };

    private static void DebeSerTransicionInvalida(Action accion) =>
        accion.Should().Throw<ReglaNegocioException>().Which.Codigo.Should().Be(Pedido.CodigoTransicionInvalida);

    // ---------- MarcarEnviado ----------

    [Fact]
    public void MarcarEnviado_PagadoConEncomienda_PasaAEnviadoConGuia()
    {
        // Arrange
        var pedido = NuevoPedido(EstadosPedido.Pagado);

        // Act
        var historial = pedido.MarcarEnviado(VendedorId, " GU-123 ", "https://cdn/guia.png", Ahora);

        // Assert
        pedido.Estado.Should().Be(EstadosPedido.Enviado);
        pedido.NumeroGuia.Should().Be("GU-123");
        pedido.GuiaEnvioUrl.Should().Be("https://cdn/guia.png");
        pedido.ActualizadoEn.Should().Be(Ahora);
        historial.EstadoAnterior.Should().Be(EstadosPedido.Pagado);
        historial.EstadoNuevo.Should().Be(EstadosPedido.Enviado);
        historial.UsuarioId.Should().Be(VendedorId);
    }

    [Fact]
    public void MarcarEnviado_PagadoEnPersona_PasaAEnPuntoEntregaSinGuia()
    {
        // Arrange
        var pedido = NuevoPedido(EstadosPedido.Pagado, entrega: TiposEntregaPublicacion.EnPersona);

        // Act
        var historial = pedido.MarcarEnviado(VendedorId, "ignorada", null, Ahora);

        // Assert
        pedido.Estado.Should().Be(EstadosPedido.EnPuntoEntrega);
        pedido.NumeroGuia.Should().BeNull();
        historial.EstadoNuevo.Should().Be(EstadosPedido.EnPuntoEntrega);
    }

    [Theory]
    [InlineData(MetodosPagoPublicacion.Efectivo, TiposEntregaPublicacion.EnPersona, EstadosPedido.EnPuntoEntrega)]
    [InlineData(MetodosPagoPublicacion.ContraEntrega, TiposEntregaPublicacion.Encomienda, EstadosPedido.Enviado)]
    public void MarcarEnviado_PendienteQueSePagaAlEntregar_Sale(string metodo, string entrega, string esperado)
    {
        // Arrange
        var pedido = NuevoPedido(EstadosPedido.Pendiente, metodo, entrega);

        // Act
        pedido.MarcarEnviado(VendedorId, "GU-1", null, Ahora);

        // Assert
        pedido.Estado.Should().Be(esperado);
    }

    [Fact]
    public void MarcarEnviado_PendientePorTransferencia_EsTransicionInvalida()
    {
        // Arrange
        var pedido = NuevoPedido(EstadosPedido.Pendiente);

        // Act / Assert
        DebeSerTransicionInvalida(() => pedido.MarcarEnviado(VendedorId, "GU-1", null, Ahora));
        pedido.Estado.Should().Be(EstadosPedido.Pendiente);
    }

    [Theory]
    [InlineData(EstadosPedido.Enviado)]
    [InlineData(EstadosPedido.EnPuntoEntrega)]
    [InlineData(EstadosPedido.Recibido)]
    [InlineData(EstadosPedido.Completado)]
    [InlineData(EstadosPedido.Cancelado)]
    [InlineData(EstadosPedido.EnDisputa)]
    public void MarcarEnviado_DesdeEstadoNoPermitido_EsTransicionInvalida(string estado)
    {
        // Arrange
        var pedido = NuevoPedido(estado, MetodosPagoPublicacion.Efectivo, TiposEntregaPublicacion.EnPersona);

        // Act / Assert
        DebeSerTransicionInvalida(() => pedido.MarcarEnviado(VendedorId, null, null, Ahora));
        pedido.Estado.Should().Be(estado);
    }

    [Fact]
    public void MarcarEnviado_EncomiendaSinGuia_LanzaGuiaObligatoria()
    {
        // Arrange
        var pedido = NuevoPedido(EstadosPedido.Pagado);

        // Act
        var act = () => pedido.MarcarEnviado(VendedorId, "  ", null, Ahora);

        // Assert
        act.Should().Throw<ReglaNegocioException>().Which.Codigo.Should().Be(Pedido.CodigoGuiaObligatoria);
        pedido.Estado.Should().Be(EstadosPedido.Pagado);
    }

    // ---------- ConfirmarRecibido ----------

    [Theory]
    [InlineData(EstadosPedido.Enviado)]
    [InlineData(EstadosPedido.EnPuntoEntrega)]
    public void ConfirmarRecibido_EnEntrega_PasaPorRecibidoYQuedaCompletado(string estado)
    {
        // Arrange
        var pedido = NuevoPedido(estado);

        // Act
        var historial = pedido.ConfirmarRecibido(CompradorId, Ahora);

        // Assert
        pedido.Estado.Should().Be(EstadosPedido.Completado);
        historial.Select(h => (h.EstadoAnterior, h.EstadoNuevo)).Should().Equal(
            (estado, EstadosPedido.Recibido), (EstadosPedido.Recibido, EstadosPedido.Completado));
        historial.Should().OnlyContain(h => h.UsuarioId == CompradorId);
    }

    [Fact]
    public void ConfirmarRecibido_Automatico_SinUsuarioYConNotaDelSistema()
    {
        // Arrange
        var pedido = NuevoPedido(EstadosPedido.Enviado);

        // Act
        var historial = pedido.ConfirmarRecibido(null, Ahora);

        // Assert
        historial[0].UsuarioId.Should().BeNull();
        historial[0].Nota.Should().Be(Pedido.NotaRecibidoAutomatico);
    }

    [Theory]
    [InlineData(EstadosPedido.Pendiente)]
    [InlineData(EstadosPedido.Pagado)]
    [InlineData(EstadosPedido.Recibido)]
    [InlineData(EstadosPedido.Completado)]
    [InlineData(EstadosPedido.Cancelado)]
    [InlineData(EstadosPedido.EnDisputa)]
    public void ConfirmarRecibido_SinEnviar_EsTransicionInvalida(string estado)
    {
        // Arrange
        var pedido = NuevoPedido(estado);

        // Act / Assert
        DebeSerTransicionInvalida(() => pedido.ConfirmarRecibido(CompradorId, Ahora));
        pedido.Estado.Should().Be(estado);
    }

    // ---------- Cancelar ----------

    [Theory]
    [InlineData(EstadosPedido.Pendiente)]
    [InlineData(EstadosPedido.Pagado)]
    public void Cancelar_PendienteOPagado_QuedaCanceladoConMotivo(string estado)
    {
        // Arrange
        var pedido = NuevoPedido(estado);

        // Act
        var historial = pedido.Cancelar(CompradorId, " Me arrepentí ", Ahora);

        // Assert
        pedido.Estado.Should().Be(EstadosPedido.Cancelado);
        historial.EstadoAnterior.Should().Be(estado);
        historial.Nota.Should().Be($"{Pedido.NotaCancelado}: Me arrepentí");
    }

    [Theory]
    [InlineData(EstadosPedido.Enviado)]
    [InlineData(EstadosPedido.EnPuntoEntrega)]
    [InlineData(EstadosPedido.Recibido)]
    [InlineData(EstadosPedido.Completado)]
    [InlineData(EstadosPedido.Cancelado)]
    [InlineData(EstadosPedido.EnDisputa)]
    public void Cancelar_DespuesDeEnviar_EsTransicionInvalida(string estado)
    {
        // Arrange
        var pedido = NuevoPedido(estado);

        // Act / Assert
        DebeSerTransicionInvalida(() => pedido.Cancelar(VendedorId, null, Ahora));
        pedido.Estado.Should().Be(estado);
    }

    // ---------- Publicación ----------

    [Fact]
    public void MarcarVendida_DejaLaPublicacionVendida()
    {
        // Arrange
        var publicacion = new Publicacion { Estado = EstadosPublicacion.EnNegociacion };

        // Act
        publicacion.MarcarVendida(Ahora);

        // Assert
        publicacion.Estado.Should().Be(EstadosPublicacion.Vendida);
    }

    [Theory]
    [InlineData(EstadosPublicacion.EnNegociacion, EstadosPublicacion.Activa)]
    [InlineData(EstadosPublicacion.Pausada, EstadosPublicacion.Pausada)]
    public void LiberarReserva_SoloDevuelveAActivaSiEstabaReservada(string estado, string esperado)
    {
        // Arrange
        var publicacion = new Publicacion { Estado = estado };

        // Act
        publicacion.LiberarReserva(Ahora);

        // Assert
        publicacion.Estado.Should().Be(esperado);
    }
}
