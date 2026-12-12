using Application.Common.Interfaces;
using Application.Features.Vendedor.DTOs;
using Application.Features.Vendedor.Interfaces;
using Application.Features.Vendedor.Services;
using CardZone.Contracts.Vendedor;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Vendedor;

public class ObtenerResumenVendedorTests
{
    private static readonly Guid VendedorId = Guid.Parse("a0000000-0000-0000-0000-000000000004");

    private readonly Mock<IResumenVendedorReadRepository> _repository = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();

    public ObtenerResumenVendedorTests()
    {
        _currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(VendedorId);
    }

    private ObtenerResumenVendedor CrearUseCase(DateTimeOffset ahora) =>
        new(_repository.Object, _currentUser.Object, new FakeTimeProvider(ahora));

    [Fact]
    public async Task EjecutarAsync_AntesDeMedianocheEnHonduras_ConsultaElMesHondurenio()
    {
        var ahora = new DateTimeOffset(2026, 12, 1, 3, 0, 0, TimeSpan.Zero); // 30-nov 21:00 en Honduras
        _repository.Setup(r => r.ObtenerTotalesAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TotalesVendedor(0, 0m, 0, 0m, 0, 0, 0));

        var response = await CrearUseCase(ahora).EjecutarAsync();

        response.VentasMes.Mes.Should().Be("2026-11");
        _repository.Verify(r => r.ObtenerTotalesAsync(
            VendedorId,
            new DateTimeOffset(2026, 11, 1, 6, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 1, 6, 0, 0, TimeSpan.Zero),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConTotales_MapeaVentasPorCobrarYAccionesEnOrdenFijo()
    {
        _repository.Setup(r => r.ObtenerTotalesAsync(VendedorId, It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TotalesVendedor(3, 7500.50m, 2, 2700m, 1, 4, 5));

        var response = await CrearUseCase(new DateTimeOffset(2026, 12, 11, 15, 0, 0, TimeSpan.Zero)).EjecutarAsync();

        response.VentasMes.Should().Be(new VentasMesDto("2026-12", 3, 7500.50m, "HNL"));
        response.PorCobrar.Should().Be(new PorCobrarDto(2, 2700m, "HNL"));
        response.Acciones.Should().Equal(
            new AccionPendienteDto(TiposAccionPendiente.ComprobantesPorConfirmar, 1),
            new AccionPendienteDto(TiposAccionPendiente.PedidosPorEnviar, 4),
            new AccionPendienteDto(TiposAccionPendiente.OfertasSinResponder, 5));
    }

    [Fact]
    public async Task EjecutarAsync_SinDatos_DevuelveCerosYLasTresAcciones()
    {
        _repository.Setup(r => r.ObtenerTotalesAsync(It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TotalesVendedor(0, 0m, 0, 0m, 0, 0, 0));

        var response = await CrearUseCase(new DateTimeOffset(2026, 12, 11, 15, 0, 0, TimeSpan.Zero)).EjecutarAsync();

        response.VentasMes.Cantidad.Should().Be(0);
        response.VentasMes.Monto.Should().Be(0m);
        response.PorCobrar.Should().Be(new PorCobrarDto(0, 0m, "HNL"));
        response.Acciones.Should().HaveCount(3).And.OnlyContain(a => a.Cantidad == 0);
    }
}
