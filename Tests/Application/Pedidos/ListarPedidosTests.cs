using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Pedidos.DTOs;
using Application.Features.Pedidos.Interfaces;
using Application.Features.Pedidos.Services;
using Application.Features.Pedidos.Validators;
using Core.Constants;
using FluentAssertions;
using FluentValidation;
using Moq;

namespace CardZone.Tests.Application.Pedidos;

/// <summary>HU-05.3: compras o ventas del usuario actual, paginadas y filtradas por estado.</summary>
public class ListarPedidosTests
{
    private static readonly Guid UsuarioId = Guid.Parse("05300000-0000-0000-0000-000000000001");

    private readonly Mock<IHistorialPedidosReadRepository> _repositoryMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly ListarPedidos _useCase;
    private readonly PaginadoResponse<PedidoResumenDto> _pagina = new([], 1, 20, 0);

    public ListarPedidosTests()
    {
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(UsuarioId);
        _repositoryMock
            .Setup(r => r.ListarAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_pagina);
        _useCase = new ListarPedidos(new ListarPedidosQueryValidator(), _repositoryMock.Object, _currentUserMock.Object);
    }

    [Theory]
    [InlineData("comprador", false)]
    [InlineData("vendedor", true)]
    [InlineData("Vendedor", true)]
    public async Task Listar_RolValido_ConsultaSoloLosPedidosDelUsuarioActual(string rol, bool comoVendedor)
    {
        // Act
        var resultado = await _useCase.EjecutarAsync(new ListarPedidosQuery { Rol = rol, Estado = EstadosPedido.Pagado, Pagina = 2, TamanoPagina = 10 });

        // Assert
        resultado.Should().BeSameAs(_pagina);
        _repositoryMock.Verify(r => r.ListarAsync(UsuarioId, comoVendedor, EstadosPedido.Pagado, 2, 10, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null, null, 1, 20)]
    [InlineData("admin", null, 1, 20)]
    [InlineData("comprador", "Perdido", 1, 20)]
    [InlineData("comprador", null, 0, 20)]
    [InlineData("comprador", null, 1, 51)]
    public async Task Listar_ConsultaInvalida_LanzaValidationExceptionSinConsultar(string? rol, string? estado, int pagina, int tamano)
    {
        // Act
        var act = () => _useCase.EjecutarAsync(new ListarPedidosQuery { Rol = rol, Estado = estado, Pagina = pagina, TamanoPagina = tamano });

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        _repositoryMock.Verify(r => r.ListarAsync(It.IsAny<Guid>(), It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<int>(),
            It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
