using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using FluentAssertions;

namespace CardZone.Tests.Core.Entities;

/// <summary>HU-15.1: activar un destacado y confirmar su cobro como administrador.</summary>
public class DestacadoTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid AdminId = Guid.NewGuid();

    [Fact]
    public void Activar_PorConfirmar_QuedaActivoPorLosDiasDelPaquete()
    {
        // Arrange
        var destacado = Destacado.Crear(Guid.NewGuid(), 2, Guid.NewGuid());

        // Act
        destacado.Activar(Ahora, 7);

        // Assert
        destacado.Estado.Should().Be(EstadosDestacado.Activo);
        destacado.Inicio.Should().Be(Ahora);
        destacado.Fin.Should().Be(Ahora.AddDays(7));
    }

    [Fact]
    public void Activar_YaActivo_LanzaConflictoEstado()
    {
        // Arrange
        var destacado = Destacado.Crear(Guid.NewGuid(), 2, Guid.NewGuid());
        destacado.Activar(Ahora, 7);

        // Act
        var act = () => destacado.Activar(Ahora.AddDays(1), 7);

        // Assert
        act.Should().Throw<ConflictoEstadoException>().Which.Codigo.Should().Be(ConflictoEstadoException.EstadoInvalido);
    }

    [Theory]
    [InlineData("https://cdn/comprobante.png", EstadosTransaccion.ComprobanteEnviado)]
    [InlineData(null, EstadosTransaccion.Pendiente)]
    public void ConfirmarPorAdministrador_PendienteOConComprobante_QuedaConfirmada(string? comprobante, string estadoInicial)
    {
        // Arrange
        var transaccion = Transaccion.CrearCobroDestacado(Guid.NewGuid(), 45m, MetodosPagoPublicacion.Transferencia, comprobante, Ahora);
        transaccion.Estado.Should().Be(estadoInicial);

        // Act
        transaccion.ConfirmarPorAdministrador(AdminId, Ahora);

        // Assert
        transaccion.EsDestacado.Should().BeTrue();
        transaccion.Estado.Should().Be(EstadosTransaccion.Confirmada);
        transaccion.ConfirmadaPor.Should().Be(AdminId);
        transaccion.ConfirmadaEn.Should().Be(Ahora);
    }

    [Fact]
    public void ConfirmarPorAdministrador_YaConfirmada_LanzaConflictoEstado()
    {
        // Arrange
        var transaccion = Transaccion.CrearCobroDestacado(Guid.NewGuid(), 45m, MetodosPagoPublicacion.Transferencia, null, Ahora);
        transaccion.ConfirmarPorAdministrador(AdminId, Ahora);

        // Act
        var act = () => transaccion.ConfirmarPorAdministrador(AdminId, Ahora);

        // Assert
        act.Should().Throw<ConflictoEstadoException>();
    }
}
