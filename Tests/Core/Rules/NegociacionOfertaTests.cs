using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;

namespace CardZone.Tests.Core.Rules;

/// <summary>HU-07.2: reglas de la entidad Oferta y de la negociación (turnos, montos, vencimiento a las 48 h).</summary>
public class NegociacionOfertaTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid CompradorId = Guid.Parse("07200000-0000-0000-0000-000000000001");
    private static readonly Guid VendedorId = Guid.Parse("07200000-0000-0000-0000-000000000002");
    private static readonly Guid OtroId = Guid.Parse("07200000-0000-0000-0000-000000000003");

    private readonly Conversacion _conversacion = Conversacion.Crear(Guid.NewGuid(), CompradorId, VendedorId, Ahora);

    private Oferta Ofertar(Guid autorId, decimal monto, Oferta? padre = null, DateTimeOffset? cuando = null) =>
        Oferta.Crear(_conversacion.Id, autorId, monto, padre?.Id, cuando ?? Ahora);

    private NegociacionOferta Negociacion(params Oferta[] rondas) => new(_conversacion, rondas, 1000m);

    // ---------- Oferta ----------

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Crear_MontoNoPositivo_LanzaDomainException(decimal monto)
    {
        // Act
        var accion = () => Ofertar(CompradorId, monto);

        // Assert
        accion.Should().Throw<DomainException>();
    }

    [Fact]
    public void Crear_MontoValido_QuedaPendienteYVenceA48Horas()
    {
        // Act
        var oferta = Ofertar(CompradorId, 800m);

        // Assert
        oferta.Estado.Should().Be(EstadosOferta.Pendiente);
        oferta.VenceEn.Should().Be(Ahora.AddHours(48));
        oferta.EstaVencida(Ahora.AddHours(47.9)).Should().BeFalse();
        oferta.EstaVencida(Ahora.AddHours(48)).Should().BeTrue();
    }

    [Fact]
    public void Aceptar_OfertaYaRespondida_LanzaInvalidOperation()
    {
        // Arrange
        var oferta = Ofertar(CompradorId, 800m);
        oferta.Rechazar(Ahora);

        // Act
        var accion = () => oferta.Aceptar(Ahora);

        // Assert
        accion.Should().Throw<InvalidOperationException>();
        oferta.Estado.Should().Be(EstadosOferta.Rechazada);
        oferta.RespondidaEn.Should().Be(Ahora);
    }

    [Fact]
    public void EstaVencida_OfertaRespondida_EsFalse()
    {
        // Arrange
        var oferta = Ofertar(CompradorId, 800m);
        oferta.Aceptar(Ahora);

        // Act / Assert
        oferta.EstaVencida(Ahora.AddDays(10)).Should().BeFalse();
    }

    // ---------- Montos (R3, R4, R7) ----------

    [Theory]
    [InlineData(1000, 500)]
    [InlineData(999.99, 500)]
    [InlineData(1500, 750)]
    public void MontoMinimo_EsLaMitadRedondeadaHaciaArribaAlCentavo(decimal precio, decimal esperado)
    {
        // Act / Assert
        NegociacionOferta.MontoMinimo(precio).Should().Be(esperado);
    }

    [Theory]
    [InlineData(500, null)]
    [InlineData(999.99, null)]
    [InlineData(499.99, "La oferta mínima es L 500.00.")]
    [InlineData(1000, "La oferta debe ser menor que el precio publicado (L 1,000.00).")]
    public void ErrorMontoInicial_ValidaEntreMitadYPrecio(decimal monto, string? esperado)
    {
        // Act / Assert
        NegociacionOferta.ErrorMontoInicial(monto, 1000m).Should().Be(esperado);
    }

    [Fact]
    public void ErrorContraoferta_VendedorSobreOfertaInicial_DebeQuedarEntreOfertaYPrecio()
    {
        // Arrange
        var negociacion = Negociacion(Ofertar(CompradorId, 700m));

        // Act / Assert
        negociacion.ErrorContraoferta(900m).Should().BeNull();
        negociacion.ErrorContraoferta(700m).Should().Be("La contraoferta debe quedar entre L 700.00 y L 1,000.00.");
        negociacion.ErrorContraoferta(650m).Should().NotBeNull();
    }

    [Fact]
    public void ErrorContraoferta_CompradorTrasContraoferta_DebeQuedarEntreSuOfertaYLaDelVendedor()
    {
        // Arrange
        var inicial = Ofertar(CompradorId, 700m);
        var contra = Ofertar(VendedorId, 900m, inicial);
        var negociacion = Negociacion(inicial, contra);

        // Act / Assert
        negociacion.ErrorContraoferta(800m).Should().BeNull();
        negociacion.ErrorContraoferta(900m).Should().NotBeNull();
        negociacion.ErrorContraoferta(950m).Should().NotBeNull();
    }

    // ---------- Turnos y estados ----------

    [Fact]
    public void ValidarRespuesta_AutorDeLaUltimaOferta_LanzaNoEsSuTurno()
    {
        // Arrange
        var negociacion = Negociacion(Ofertar(CompradorId, 700m));

        // Act
        var accion = () => negociacion.ValidarRespuesta(CompradorId);

        // Assert
        accion.Should().Throw<ConflictoEstadoException>().Which.Codigo.Should().Be(NegociacionOferta.CodigoNoEsSuTurno);
    }

    [Fact]
    public void ValidarRespuesta_NoParticipante_LanzaForbidden()
    {
        // Arrange
        var negociacion = Negociacion(Ofertar(CompradorId, 700m));

        // Act
        var accion = () => negociacion.ValidarRespuesta(OtroId);

        // Assert
        accion.Should().Throw<ForbiddenException>();
    }

    [Fact]
    public void ValidarRespuesta_OfertaRespondida_LanzaOfertaResuelta()
    {
        // Arrange
        var oferta = Ofertar(CompradorId, 700m);
        oferta.Rechazar(Ahora);

        // Act
        var accion = () => Negociacion(oferta).ValidarRespuesta(VendedorId);

        // Assert
        accion.Should().Throw<ConflictoEstadoException>().Which.Codigo.Should().Be(NegociacionOferta.CodigoOfertaResuelta);
    }

    [Fact]
    public void ValidarRespuesta_OfertaVencida_LanzaOfertaVencida()
    {
        // Arrange
        var oferta = Ofertar(CompradorId, 700m);
        oferta.Vencer(Ahora);

        // Act
        var accion = () => Negociacion(oferta).ValidarRespuesta(VendedorId);

        // Assert
        accion.Should().Throw<ConflictoEstadoException>().Which.Codigo.Should().Be(NegociacionOferta.CodigoOfertaVencida);
    }

    [Fact]
    public void EstadoVisible_SegunQuienDebeResponderYElVencimiento()
    {
        // Arrange
        var inicial = Ofertar(CompradorId, 700m);
        var soloInicial = Negociacion(inicial);
        var contra = Ofertar(VendedorId, 900m, inicial);

        // Act / Assert
        soloInicial.EstadoVisible(Ahora).Should().Be(EstadosOferta.Pendiente);
        soloInicial.VenceEn(Ahora).Should().Be(Ahora.AddHours(48));
        soloInicial.EstadoVisible(Ahora.AddHours(49)).Should().Be(EstadosOferta.Vencida);
        soloInicial.VenceEn(Ahora.AddHours(49)).Should().BeNull();
        Negociacion(inicial, contra).EstadoVisible(Ahora).Should().Be(EstadosOferta.Contraofertada);
    }

    [Fact]
    public void Agrupar_SigueLaCadenaDeOfertasPadreEnOrden()
    {
        // Arrange
        var primera = Ofertar(CompradorId, 600m, cuando: Ahora.AddDays(-5));
        primera.Rechazar(Ahora.AddDays(-4));
        var segunda = Ofertar(CompradorId, 700m);
        var contra = Ofertar(VendedorId, 900m, segunda, Ahora.AddMinutes(5));

        // Act
        var negociaciones = NegociacionOferta.Agrupar(_conversacion, [contra, segunda, primera], 1000m);

        // Assert
        negociaciones.Should().HaveCount(2);
        negociaciones[0].Rondas.Should().Equal(primera);
        negociaciones[1].Rondas.Should().Equal(segunda, contra);
        negociaciones[1].Actual.Should().Be(contra);
    }

    // ---------- Textos del chat y checkout por defecto ----------

    [Fact]
    public void TextosOfertaChat_UsanLempirasConDosDecimales()
    {
        // Act / Assert
        TextosOfertaChat.Ofrecio(900m).Should().Be("Ofreció L 900.00");
        TextosOfertaChat.Contraoferto(1100m).Should().Be("Contraofertó L 1,100.00");
        TextosOfertaChat.Acepto(1100m).Should().Be("Aceptó la oferta de L 1,100.00");
    }

    [Theory]
    [InlineData(new[] { "Transferencia", "Efectivo" }, new[] { "EnPersona", "Encomienda" }, "Transferencia", "Encomienda")]
    [InlineData(new[] { "Efectivo" }, new[] { "EnPersona", "Encomienda" }, "Efectivo", "EnPersona")]
    [InlineData(new[] { "ContraEntrega", "Efectivo" }, new[] { "Encomienda" }, "ContraEntrega", "Encomienda")]
    public void OpcionPorDefecto_EligeUnaCombinacionQueAceptaElVendedor(
        string[] metodos, string[] entregas, string metodoEsperado, string entregaEsperada)
    {
        // Act
        var (metodo, entrega) = ReglasCheckout.OpcionPorDefecto(metodos, entregas);

        // Assert
        metodo.Should().Be(metodoEsperado);
        entrega.Should().Be(entregaEsperada);
    }

    [Fact]
    public void OpcionPorDefecto_SinCombinacionValida_LanzaReglaNegocio()
    {
        // Act
        var accion = () => ReglasCheckout.OpcionPorDefecto([MetodosPagoPublicacion.Efectivo], [TiposEntregaPublicacion.Encomienda]);

        // Assert
        accion.Should().Throw<ReglaNegocioException>();
    }
}
