using Application.Features.Administracion.DTOs;
using Application.Features.Administracion.Interfaces;
using FluentAssertions;
using Infrastructure.Caching;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Infrastructure.Caching;

/// <summary>HU-15.5 CA4: caché de 10 minutos que se limpia al guardar un precio.</summary>
public class ProveedorPreciosCacheadoTests
{
    private const string Clave = "destacado.7d";
    private static readonly DateTimeOffset Ahora = new(2026, 12, 11, 15, 0, 0, TimeSpan.Zero);

    private readonly Mock<IProveedorPrecios> _innerMock = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly ProveedorPreciosCacheado _proveedor;
    private readonly InvalidadorCachePrecios _invalidador;

    public ProveedorPreciosCacheadoTests()
    {
        _proveedor = new ProveedorPreciosCacheado(_innerMock.Object, _cache, new FakeTimeProvider(Ahora));
        _invalidador = new InvalidadorCachePrecios(_cache);
    }

    private void DevuelveDeLaBase(params decimal[] montos)
    {
        var secuencia = _innerMock.SetupSequence(i => i.ObtenerPrecioVigenteAsync(Clave, It.IsAny<CancellationToken>()));
        foreach (var monto in montos)
            secuencia = secuencia.ReturnsAsync(new PrecioVigente(Clave, monto, "HNL", Ahora.AddDays(-1), null));
    }

    [Fact]
    public async Task ObtenerPrecioVigenteAsync_SegundaLectura_SaleDeLaCacheSinConsultarLaBase()
    {
        DevuelveDeLaBase(75m, 90m);

        var primera = await _proveedor.ObtenerPrecioVigenteAsync(Clave);
        var segunda = await _proveedor.ObtenerPrecioVigenteAsync(Clave);

        segunda.Monto.Should().Be(primera.Monto).And.Be(75m);
        _innerMock.Verify(i => i.ObtenerPrecioVigenteAsync(Clave, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Invalidar_DespuesDeGuardarUnPrecio_LaSiguienteLecturaTraeElNuevoValor()
    {
        DevuelveDeLaBase(75m, 90m);
        await _proveedor.ObtenerPrecioVigenteAsync(Clave);

        _invalidador.Invalidar(Clave);
        var despues = await _proveedor.ObtenerPrecioVigenteAsync(Clave);

        despues.Monto.Should().Be(90m);
        _innerMock.Verify(i => i.ObtenerPrecioVigenteAsync(Clave, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Invalidar_OtraClave_NoAfectaLaCacheDeEstaClave()
    {
        DevuelveDeLaBase(75m, 90m);
        await _proveedor.ObtenerPrecioVigenteAsync(Clave);

        _invalidador.Invalidar("plan.pro.mensual");
        var despues = await _proveedor.ObtenerPrecioVigenteAsync(Clave);

        despues.Monto.Should().Be(75m);
    }

    [Fact]
    public void CalcularDuracion_SinPrecioProgramado_EsDeDiezMinutos()
    {
        ProveedorPreciosCacheado.CalcularDuracion(Ahora, null).Should().Be(TimeSpan.FromMinutes(10));
    }

    [Fact]
    public void CalcularDuracion_PrecioFuturoDentroDeLosDiezMinutos_VenceCuandoEntraElNuevo()
    {
        ProveedorPreciosCacheado.CalcularDuracion(Ahora, Ahora.AddMinutes(3)).Should().Be(TimeSpan.FromMinutes(3));
    }

    [Fact]
    public void CalcularDuracion_PrecioFuturoLejano_EsDeDiezMinutos()
    {
        ProveedorPreciosCacheado.CalcularDuracion(Ahora, Ahora.AddDays(2)).Should().Be(TimeSpan.FromMinutes(10));
    }

    [Fact]
    public async Task ObtenerPrecioVigenteAsync_PrecioFuturoYaAlcanzado_NoSeCachea()
    {
        _innerMock
            .Setup(i => i.ObtenerPrecioVigenteAsync(Clave, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrecioVigente(Clave, 75m, "HNL", Ahora.AddDays(-1), Ahora));

        await _proveedor.ObtenerPrecioVigenteAsync(Clave);
        await _proveedor.ObtenerPrecioVigenteAsync(Clave);

        _innerMock.Verify(i => i.ObtenerPrecioVigenteAsync(Clave, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
