using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using Application.Features.Administracion.Services;
using Core.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Administracion;

/// <summary>HU-15.5 CA3: los servicios leen el precio vigente de la base (nunca de una constante).</summary>
public class ProveedorPreciosTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 11, 15, 0, 0, TimeSpan.Zero);

    private readonly Mock<IConfiguracionPrecioRepository> _repositoryMock = new();
    private readonly ProveedorPrecios _proveedor;

    public ProveedorPreciosTests()
    {
        _proveedor = new ProveedorPrecios(_repositoryMock.Object, new FakeTimeProvider(Ahora));
    }

    [Fact]
    public async Task ObtenerPrecioVigenteAsync_ClaveConPrecio_DevuelveElDeLaBaseConsultandoConLaHoraActual()
    {
        var vigente = new PrecioVigente("destacado.7d", 75.00m, "HNL", Ahora.AddDays(-3), Ahora.AddDays(2));
        _repositoryMock
            .Setup(r => r.ObtenerVigenteAsync("destacado.7d", Ahora, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vigente);

        var precio = await _proveedor.ObtenerPrecioVigenteAsync("destacado.7d");

        precio.Should().Be(vigente);
    }

    [Fact]
    public async Task ObtenerPrecioVigenteAsync_SinPrecioVigente_LanzaNotFound()
    {
        _repositoryMock
            .Setup(r => r.ObtenerVigenteAsync("plan.desconocido", Ahora, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PrecioVigente?)null);

        var accion = () => _proveedor.ObtenerPrecioVigenteAsync("plan.desconocido");

        await accion.Should().ThrowAsync<NotFoundException>().WithMessage("*plan.desconocido*");
    }
}
