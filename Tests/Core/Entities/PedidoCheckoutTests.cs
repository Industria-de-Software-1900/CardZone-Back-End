using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;

namespace CardZone.Tests.Core.Entities;

/// <summary>HU-05.1: reglas de checkout, reserva de la publicación y creación del pedido.</summary>
public class PedidoCheckoutTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid VendedorId = Guid.NewGuid();
    private static readonly Guid CompradorId = Guid.NewGuid();

    private static Publicacion NuevaPublicacion(string modalidad = ModalidadesPublicacion.Venta, decimal? precio = 1500m) => new()
    {
        Id = Guid.NewGuid(),
        VendedorId = VendedorId,
        Titulo = "Charizard",
        Modalidad = modalidad,
        Precio = precio,
        CostoEnvio = 120m,
        MetodosPago = [MetodosPagoPublicacion.Transferencia, MetodosPagoPublicacion.Efectivo],
        TipoEntrega = [TiposEntregaPublicacion.EnPersona, TiposEntregaPublicacion.Encomienda],
        Estado = EstadosPublicacion.Activa
    };

    // ---------- ReglasCheckout ----------

    [Theory]
    [InlineData(MetodosPagoPublicacion.Transferencia, TiposEntregaPublicacion.EnPersona, true)]
    [InlineData(MetodosPagoPublicacion.Transferencia, TiposEntregaPublicacion.Encomienda, true)]
    [InlineData(MetodosPagoPublicacion.Efectivo, TiposEntregaPublicacion.EnPersona, true)]
    [InlineData(MetodosPagoPublicacion.Efectivo, TiposEntregaPublicacion.Encomienda, false)]
    [InlineData(MetodosPagoPublicacion.ContraEntrega, TiposEntregaPublicacion.Encomienda, true)]
    [InlineData(MetodosPagoPublicacion.ContraEntrega, TiposEntregaPublicacion.EnPersona, false)]
    public void EntregaCompatible_SegunMetodo(string metodo, string entrega, bool esperado)
    {
        // Act / Assert
        ReglasCheckout.EntregaCompatible(metodo, entrega).Should().Be(esperado);
    }

    [Theory]
    [InlineData(TiposEntregaPublicacion.Encomienda, 120)]
    [InlineData(TiposEntregaPublicacion.EnPersona, 0)]
    public void CostoEntrega_SoloSeCobraConEncomienda(string entrega, decimal esperado)
    {
        // Act / Assert
        ReglasCheckout.CostoEntrega(entrega, 120m).Should().Be(esperado);
    }

    // ---------- Reserva ----------

    [Fact]
    public void ReservarParaCompra_Activa_PasaAEnNegociacion()
    {
        // Arrange
        var publicacion = NuevaPublicacion();

        // Act
        publicacion.ReservarParaCompra(CompradorId, MetodosPagoPublicacion.Transferencia, TiposEntregaPublicacion.Encomienda, Ahora);

        // Assert
        publicacion.Estado.Should().Be(EstadosPublicacion.EnNegociacion);
        publicacion.ActualizadoEn.Should().Be(Ahora);
    }

    [Fact]
    public void ReservarParaCompra_AnuncioPropio_LanzaDomainException()
    {
        // Arrange
        var publicacion = NuevaPublicacion();

        // Act
        var act = () => publicacion.ReservarParaCompra(VendedorId, MetodosPagoPublicacion.Efectivo, TiposEntregaPublicacion.EnPersona, Ahora);

        // Assert
        act.Should().Throw<DomainException>();
        publicacion.Estado.Should().Be(EstadosPublicacion.Activa);
    }

    [Theory]
    [InlineData(EstadosPublicacion.EnNegociacion)]
    [InlineData(EstadosPublicacion.Pausada)]
    [InlineData(EstadosPublicacion.Vendida)]
    public void ReservarParaCompra_NoActiva_LanzaNoDisponible(string estado)
    {
        // Arrange
        var publicacion = NuevaPublicacion();
        publicacion.Estado = estado;

        // Act
        var act = () => publicacion.ReservarParaCompra(CompradorId, MetodosPagoPublicacion.Efectivo, TiposEntregaPublicacion.EnPersona, Ahora);

        // Assert
        act.Should().Throw<ConflictoEstadoException>().Which.Codigo.Should().Be(Publicacion.CodigoNoDisponible);
    }

    [Fact]
    public void ReservarParaCompra_Eliminada_LanzaNoDisponible()
    {
        // Arrange
        var publicacion = NuevaPublicacion();
        publicacion.EliminadoEn = Ahora.AddDays(-1);

        // Act
        var act = () => publicacion.ReservarParaCompra(CompradorId, MetodosPagoPublicacion.Efectivo, TiposEntregaPublicacion.EnPersona, Ahora);

        // Assert
        act.Should().Throw<ConflictoEstadoException>();
    }

    [Fact]
    public void ReservarParaCompra_SoloIntercambio_LanzaReglaNegocio()
    {
        // Arrange
        var publicacion = NuevaPublicacion(ModalidadesPublicacion.Trade, precio: null);

        // Act
        var act = () => publicacion.ReservarParaCompra(CompradorId, MetodosPagoPublicacion.Efectivo, TiposEntregaPublicacion.EnPersona, Ahora);

        // Assert
        act.Should().Throw<ReglaNegocioException>().Which.Codigo.Should().Be(Publicacion.CodigoSoloIntercambio);
    }

    [Theory]
    [InlineData(MetodosPagoPublicacion.ContraEntrega, TiposEntregaPublicacion.Encomienda, Publicacion.CodigoMetodoNoAceptado)]
    [InlineData(MetodosPagoPublicacion.Efectivo, TiposEntregaPublicacion.EnPersona, Publicacion.CodigoEntregaNoAceptada)]
    public void ReservarParaCompra_OpcionQueElVendedorNoAcepta_LanzaReglaNegocio(string metodo, string entrega, string codigo)
    {
        // Arrange
        var publicacion = NuevaPublicacion();
        if (codigo == Publicacion.CodigoEntregaNoAceptada)
            publicacion.TipoEntrega = [TiposEntregaPublicacion.Encomienda];

        // Act
        var act = () => publicacion.ReservarParaCompra(CompradorId, metodo, entrega, Ahora);

        // Assert
        act.Should().Throw<ReglaNegocioException>().Which.Codigo.Should().Be(codigo);
        publicacion.Estado.Should().Be(EstadosPublicacion.Activa);
    }

    // ---------- Pedido.Crear ----------

    [Fact]
    public void Crear_ConEncomienda_SumaElEnvioYNoGuardaPuntoDeEncuentro()
    {
        // Arrange
        var publicacion = NuevaPublicacion();

        // Act
        var pedido = Pedido.Crear(publicacion, CompradorId, 1500m, null, MetodosPagoPublicacion.Transferencia,
            TiposEntregaPublicacion.Encomienda, "Mall Multiplaza", Ahora);

        // Assert
        pedido.Estado.Should().Be(EstadosPedido.Pendiente);
        pedido.VendedorId.Should().Be(VendedorId);
        pedido.CostoEntrega.Should().Be(120m);
        pedido.TotalCalculado.Should().Be(1620m);
        pedido.PuntoEncuentro.Should().BeNull();
    }

    [Fact]
    public void Crear_EnPersona_SinCostoYConPuntoRecortado()
    {
        // Act
        var pedido = Pedido.Crear(NuevaPublicacion(), CompradorId, 1500m, null, MetodosPagoPublicacion.Efectivo,
            TiposEntregaPublicacion.EnPersona, "  Mall Multiplaza  ", Ahora);

        // Assert
        pedido.CostoEntrega.Should().Be(0m);
        pedido.TotalCalculado.Should().Be(1500m);
        pedido.PuntoEncuentro.Should().Be("Mall Multiplaza");
    }

    [Fact]
    public void Crear_CombinacionInvalida_LanzaDomainException()
    {
        // Act
        var act = () => Pedido.Crear(NuevaPublicacion(), CompradorId, 1500m, null, MetodosPagoPublicacion.Efectivo,
            TiposEntregaPublicacion.Encomienda, null, Ahora);

        // Assert
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void RegistrarCreacion_SinEstadoAnteriorAPendiente()
    {
        // Arrange
        var pedido = Pedido.Crear(NuevaPublicacion(), CompradorId, 1500m, null, MetodosPagoPublicacion.Efectivo,
            TiposEntregaPublicacion.EnPersona, "Parque central", Ahora);

        // Act
        var historial = pedido.RegistrarCreacion();

        // Assert
        historial.EstadoAnterior.Should().BeNull();
        historial.EstadoNuevo.Should().Be(EstadosPedido.Pendiente);
        historial.UsuarioId.Should().Be(CompradorId);
    }
}
