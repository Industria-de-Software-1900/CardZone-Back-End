using Core.Rules;
using FluentAssertions;

namespace CardZone.Tests.Core.Rules;

/// <summary>HU-10.1: plazo de 48 h del vendedor y formato de la nota de rechazo.</summary>
public class PagoRulesTests
{
    private static readonly DateTimeOffset Subido = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void VenceEn_SumaCuarentaYOchoHoras()
    {
        PlazoConfirmacionPago.VenceEn(Subido).Should().Be(new DateTimeOffset(2026, 12, 12, 12, 0, 0, TimeSpan.Zero));
    }

    [Theory]
    [InlineData(47 * 60 + 59, false)]
    [InlineData(48 * 60, true)]
    [InlineData(72 * 60, true)]
    public void EstaVencido_SegunMinutosTranscurridos(int minutos, bool vencido)
    {
        PlazoConfirmacionPago.EstaVencido(Subido, Subido.AddMinutes(minutos)).Should().Be(vencido);
    }

    [Theory]
    [InlineData(null, "Comprobante rechazado")]
    [InlineData("   ", "Comprobante rechazado")]
    [InlineData(" Monto incorrecto ", "Comprobante rechazado: Monto incorrecto")]
    public void CrearNota_ConYSinMotivo(string? motivo, string nota)
    {
        NotaRechazoPago.Crear(motivo).Should().Be(nota);
    }

    [Theory]
    [InlineData("Comprobante rechazado: Monto incorrecto", "Monto incorrecto")]
    [InlineData("Comprobante rechazado", null)]
    [InlineData("Comprobante confirmado", null)]
    [InlineData(null, null)]
    public void ExtraerMotivo_SoloDeNotasDeRechazo(string? nota, string? motivo)
    {
        NotaRechazoPago.ExtraerMotivo(nota).Should().Be(motivo);
    }

    [Fact]
    public void LongitudMaximaMotivo_LaNotaCabeEnTrescientosCaracteres()
    {
        NotaRechazoPago.Crear(new string('x', NotaRechazoPago.LongitudMaximaMotivo)).Should().HaveLength(300);
    }
}
