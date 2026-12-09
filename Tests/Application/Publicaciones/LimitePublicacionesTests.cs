using Core.Enums;
using Core.Exceptions;
using Core.Rules;
using FluentAssertions;

namespace CardZone.Tests.Application.Publicaciones;

public class LimitePublicacionesTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ValidarNuevaActiva_PlanGratisBajoElLimite_NoLanza(int activas)
    {
        var accion = () => LimitePublicaciones.ValidarNuevaActiva(PlanUsuario.Gratis, activas);

        accion.Should().NotThrow();
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void ValidarNuevaActiva_PlanGratisEnElLimite_LanzaLimitePlan(int activas)
    {
        var accion = () => LimitePublicaciones.ValidarNuevaActiva(PlanUsuario.Gratis, activas);

        accion.Should().Throw<ReglaNegocioException>()
            .Which.Codigo.Should().Be("LIMITE_PLAN");
    }

    [Fact]
    public void ValidarNuevaActiva_PlanProConMuchasActivas_NoLanza()
    {
        var accion = () => LimitePublicaciones.ValidarNuevaActiva(PlanUsuario.Pro, 50);

        accion.Should().NotThrow();
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(1, 1)]
    [InlineData(2, 0)]
    [InlineData(5, 0)]
    public void Restantes_PlanGratis_DevuelveCupoDisponible(int activas, int esperadas)
    {
        LimitePublicaciones.Restantes(PlanUsuario.Gratis, activas).Should().Be(esperadas);
    }

    [Fact]
    public void Restantes_PlanPro_DevuelveNullSinLimite()
    {
        LimitePublicaciones.Restantes(PlanUsuario.Pro, 10).Should().BeNull();
    }
}
