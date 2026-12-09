using Core.Constants;
using Core.Entities;
using Core.Enums;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;

namespace CardZone.Tests.Application.Publicaciones;

/// <summary>HU-02.4: transiciones de estado de la entidad Publicacion.</summary>
public class PublicacionEstadoTests
{
    private static readonly DateTimeOffset Creada = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Ahora = new(2026, 12, 8, 15, 0, 0, TimeSpan.Zero);

    private static Publicacion EnEstado(string estado) => new()
    {
        Id = Guid.NewGuid(),
        VendedorId = Guid.NewGuid(),
        Estado = estado,
        CreadoEn = Creada,
        ActualizadoEn = Creada
    };

    [Fact]
    public void Pausar_Activa_QuedaPausadaYActualizaFecha()
    {
        var publicacion = EnEstado(EstadosPublicacion.Activa);

        publicacion.Pausar(Ahora);

        publicacion.Estado.Should().Be(EstadosPublicacion.Pausada);
        publicacion.ActualizadoEn.Should().Be(Ahora);
    }

    [Theory]
    [InlineData(EstadosPublicacion.Pausada)]
    [InlineData(EstadosPublicacion.EnNegociacion)]
    [InlineData(EstadosPublicacion.Vendida)]
    [InlineData(EstadosPublicacion.Oculta)]
    public void Pausar_NoActiva_LanzaEstadoInvalidoSinCambiar(string estado)
    {
        var publicacion = EnEstado(estado);

        var accion = () => publicacion.Pausar(Ahora);

        accion.Should().Throw<ConflictoEstadoException>()
            .Which.Codigo.Should().Be(ConflictoEstadoException.EstadoInvalido);
        publicacion.Estado.Should().Be(estado);
        publicacion.ActualizadoEn.Should().Be(Creada);
    }

    [Fact]
    public void Reactivar_PausadaConCupo_QuedaActiva()
    {
        var publicacion = EnEstado(EstadosPublicacion.Pausada);

        publicacion.Reactivar(Ahora, PlanUsuario.Gratis, activasDelVendedor: 1);

        publicacion.Estado.Should().Be(EstadosPublicacion.Activa);
        publicacion.ActualizadoEn.Should().Be(Ahora);
    }

    [Theory]
    [InlineData(EstadosPublicacion.Activa)]
    [InlineData(EstadosPublicacion.EnNegociacion)]
    [InlineData(EstadosPublicacion.Vendida)]
    [InlineData(EstadosPublicacion.Oculta)]
    public void Reactivar_NoPausada_LanzaEstadoInvalido(string estado)
    {
        var publicacion = EnEstado(estado);

        var accion = () => publicacion.Reactivar(Ahora, PlanUsuario.Pro, 0);

        accion.Should().Throw<ConflictoEstadoException>()
            .Which.Codigo.Should().Be(ConflictoEstadoException.EstadoInvalido);
        publicacion.Estado.Should().Be(estado);
    }

    [Fact]
    public void Reactivar_PausadaPlanGratisConDosActivas_LanzaLimitePlanSinCambiar()
    {
        var publicacion = EnEstado(EstadosPublicacion.Pausada);

        var accion = () => publicacion.Reactivar(Ahora, PlanUsuario.Gratis, activasDelVendedor: 2);

        var error = accion.Should().Throw<ReglaNegocioException>().Which;
        error.Should().NotBeOfType<ConflictoEstadoException>();
        error.Codigo.Should().Be(LimitePublicaciones.CodigoError);
        publicacion.Estado.Should().Be(EstadosPublicacion.Pausada);
    }

    [Fact]
    public void Reactivar_PausadaPlanProConMuchasActivas_QuedaActiva()
    {
        var publicacion = EnEstado(EstadosPublicacion.Pausada);

        publicacion.Reactivar(Ahora, PlanUsuario.Pro, activasDelVendedor: 30);

        publicacion.Estado.Should().Be(EstadosPublicacion.Activa);
    }

    [Theory]
    [InlineData(EstadosPublicacion.Activa)]
    [InlineData(EstadosPublicacion.Pausada)]
    [InlineData(EstadosPublicacion.Vendida)]
    public void Eliminar_NoEliminada_MarcaBorradoLogicoSinCambiarEstado(string estado)
    {
        var publicacion = EnEstado(estado);

        publicacion.Eliminar(Ahora);

        publicacion.EliminadoEn.Should().Be(Ahora);
        publicacion.EstaEliminada().Should().BeTrue();
        publicacion.Estado.Should().Be(estado);
    }

    [Fact]
    public void Eliminar_YaEliminada_LanzaEstadoInvalido()
    {
        var publicacion = EnEstado(EstadosPublicacion.Activa);
        publicacion.Eliminar(Creada);

        var accion = () => publicacion.Eliminar(Ahora);

        accion.Should().Throw<ConflictoEstadoException>();
        publicacion.EliminadoEn.Should().Be(Creada);
    }

    [Fact]
    public void ValidarEditable_Vendida_LanzaEstadoInvalido()
    {
        var accion = () => EnEstado(EstadosPublicacion.Vendida).ValidarEditable();

        accion.Should().Throw<ConflictoEstadoException>()
            .Which.Codigo.Should().Be(ConflictoEstadoException.EstadoInvalido);
    }

    [Theory]
    [InlineData(EstadosPublicacion.Activa)]
    [InlineData(EstadosPublicacion.Pausada)]
    [InlineData(EstadosPublicacion.EnNegociacion)]
    [InlineData(EstadosPublicacion.Oculta)]
    public void ValidarEditable_NoVendida_NoLanza(string estado)
    {
        var accion = () => EnEstado(estado).ValidarEditable();

        accion.Should().NotThrow();
    }
}
