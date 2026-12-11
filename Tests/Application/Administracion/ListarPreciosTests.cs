using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using Application.Features.Administracion.Services;
using CardZone.Contracts.Administracion;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Administracion;

/// <summary>HU-15.5 CA1: precio vigente e historial de cada clave; precio futuro como programado.</summary>
public class ListarPreciosTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 11, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid AdminId = Guid.Parse("a0000000-0000-0000-0000-000000000001");

    private readonly Mock<IConfiguracionPrecioRepository> _repositoryMock = new();
    private readonly ListarPrecios _useCase;

    public ListarPreciosTests()
    {
        _useCase = new ListarPrecios(_repositoryMock.Object, new FakeTimeProvider(Ahora));
    }

    private void ConRegistros(params RegistroPrecio[] registros) =>
        _repositoryMock.Setup(r => r.ListarAsync(It.IsAny<CancellationToken>())).ReturnsAsync(registros);

    [Fact]
    public async Task EjecutarAsync_ConAnteriorVigenteYFuturo_MarcaCadaEstadoYElVigenteEsElUltimoQueYaEmpezo()
    {
        ConRegistros(
            new RegistroPrecio("destacado.7d", 1.00m, "HNL", Ahora.AddMonths(-11), null),
            new RegistroPrecio("destacado.7d", 90.00m, "HNL", Ahora.AddDays(5), AdminId),
            new RegistroPrecio("destacado.7d", 75.00m, "HNL", Ahora.AddDays(-1), AdminId));

        var resultado = await _useCase.EjecutarAsync();

        var clave = resultado.Precios.Should().ContainSingle().Subject;
        clave.Clave.Should().Be("destacado.7d");
        clave.Moneda.Should().Be("HNL");
        clave.Vigente.Should().Be(new PrecioRegistroDto(75.00m, Ahora.AddDays(-1), AdminId, EstadosPrecio.Vigente));
        clave.Historial.Select(h => (h.Monto, h.Estado)).Should().Equal(
            (90.00m, EstadosPrecio.Programado),
            (75.00m, EstadosPrecio.Vigente),
            (1.00m, EstadosPrecio.Anterior));
    }

    [Fact]
    public async Task EjecutarAsync_PrecioQueEmpiezaJustoAhora_EsElVigente()
    {
        ConRegistros(
            new RegistroPrecio("plan.pro.mensual", 149.00m, "HNL", Ahora.AddMonths(-11), null),
            new RegistroPrecio("plan.pro.mensual", 199.00m, "HNL", Ahora, AdminId));

        var resultado = await _useCase.EjecutarAsync();

        resultado.Precios[0].Vigente!.Monto.Should().Be(199.00m);
    }

    [Fact]
    public async Task EjecutarAsync_ClaveSoloConPrecioFuturo_NoTieneVigente()
    {
        ConRegistros(new RegistroPrecio("destacado.15d", 120.00m, "HNL", Ahora.AddDays(1), AdminId));

        var resultado = await _useCase.EjecutarAsync();

        resultado.Precios[0].Vigente.Should().BeNull();
        resultado.Precios[0].Historial.Should().ContainSingle(h => h.Estado == EstadosPrecio.Programado);
    }

    [Fact]
    public async Task EjecutarAsync_VariasClaves_LasAgrupaYOrdenaPorClave()
    {
        ConRegistros(
            new RegistroPrecio("plan.pro.mensual", 149.00m, "HNL", Ahora.AddDays(-1), null),
            new RegistroPrecio("destacado.3d", 1.00m, "HNL", Ahora.AddDays(-1), null),
            new RegistroPrecio("destacado.7d", 1.00m, "HNL", Ahora.AddDays(-1), null));

        var resultado = await _useCase.EjecutarAsync();

        resultado.Precios.Select(p => p.Clave).Should().Equal("destacado.3d", "destacado.7d", "plan.pro.mensual");
    }
}
