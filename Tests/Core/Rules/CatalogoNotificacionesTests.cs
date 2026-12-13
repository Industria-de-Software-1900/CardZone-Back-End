using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;

namespace CardZone.Tests.Core.Rules;

/// <summary>HU-14.1 / EP-14: qué avisos son obligatorios y reglas de la entidad Notificacion.</summary>
public class CatalogoNotificacionesTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(TiposNotificacion.ComprobanteEnviado)]
    [InlineData(TiposNotificacion.PagoConfirmado)]
    [InlineData(TiposNotificacion.PagoRechazado)]
    [InlineData(TiposNotificacion.PagoSinRespuesta)]
    [InlineData(TiposNotificacion.ContrasenaRestablecida)]
    [InlineData("TipoDesconocido")]
    public void EsObligatoria_PagosSeguridadYDesconocidos(string tipo)
    {
        CatalogoNotificaciones.EsObligatoria(tipo).Should().BeTrue();
    }

    [Theory]
    [InlineData(TiposNotificacion.MensajeNuevo)]
    [InlineData(TiposNotificacion.OfertaRecibida)]
    [InlineData(TiposNotificacion.PedidoActualizado)]
    [InlineData(TiposNotificacion.AlertaBusqueda)]
    public void EsObligatoria_ConfigurablesNo(string tipo)
    {
        CatalogoNotificaciones.EsObligatoria(tipo).Should().BeFalse();
    }

    [Fact]
    public void ValidarDesactivable_Obligatorio_LanzaReglaNegocio()
    {
        var act = () => CatalogoNotificaciones.ValidarDesactivable(
            TiposNotificacion.PagoConfirmado, CanalesNotificacion.Correo);

        act.Should().Throw<ReglaNegocioException>()
            .Which.Codigo.Should().Be(CatalogoNotificaciones.CodigoPreferenciaObligatoria);
    }

    [Fact]
    public void Tipos_CabenEnLaColumnaYNoSeRepiten()
    {
        CatalogoNotificaciones.Tipos.Should().OnlyContain(t => t.Tipo.Length <= 30);
        CatalogoNotificaciones.Tipos.Select(t => t.Tipo).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void CrearNotificacion_TextosLargos_SeRecortanAlLimiteDeLaTabla()
    {
        var notificacion = Notificacion.Crear(Guid.NewGuid(), TiposNotificacion.PagoRechazado,
            new string('t', 200), new string('x', 400), "/" + new string('e', 250), Ahora);

        notificacion.Titulo.Should().HaveLength(Notificacion.LongitudMaximaTitulo).And.EndWith("…");
        notificacion.Texto.Should().HaveLength(Notificacion.LongitudMaximaTexto).And.EndWith("…");
        notificacion.Enlace.Should().BeNull();
    }

    [Fact]
    public void MarcarLeida_EsIdempotente()
    {
        var notificacion = Notificacion.Crear(Guid.NewGuid(), TiposNotificacion.PagoConfirmado, "t", "x", null, Ahora);

        notificacion.MarcarLeida(Ahora.AddMinutes(1));
        notificacion.MarcarLeida(Ahora.AddMinutes(5));

        notificacion.LeidaEn.Should().Be(Ahora.AddMinutes(1));
        notificacion.EstaLeida.Should().BeTrue();
    }
}
