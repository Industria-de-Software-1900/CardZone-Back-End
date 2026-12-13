using Application.Common.DTOs;
using Application.Common.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Notificaciones.Services;
using Application.Features.Notificaciones.Validators;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Notificaciones;

/// <summary>HU-14.1: listar paginado, contador de no leídas, marcar una y marcar todas como leídas.</summary>
public class BandejaNotificacionesTests
{
    private static readonly Guid UsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000311");
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly Mock<INotificacionReadRepository> _readRepoMock = new();
    private readonly Mock<INotificacionWriteRepository> _writeRepoMock = new();
    private readonly Mock<ICurrentUserService> _currentUserMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly FakeTimeProvider _tiempo = new(Ahora);

    public BandejaNotificacionesTests()
    {
        _currentUserMock.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(UsuarioId);
    }

    private ListarNotificaciones Listar() =>
        new(new ListarNotificacionesQueryValidator(), _readRepoMock.Object, _currentUserMock.Object);

    private MarcarNotificacionLeida MarcarLeida() =>
        new(_writeRepoMock.Object, _currentUserMock.Object, _unitOfWorkMock.Object, _tiempo);

    private static Notificacion NuevaNotificacion() =>
        Notificacion.Crear(UsuarioId, TiposNotificacion.PagoConfirmado, "Pago confirmado", "Listo.", "/pedidos/c01",
            Ahora.AddHours(-1));

    [Fact]
    public async Task Listar_ConsultaValida_DevuelveLaPaginaDelUsuarioActual()
    {
        // Arrange
        var query = new ListarNotificacionesQuery { Pagina = 2, TamanoPagina = 10, SoloNoLeidas = true };
        var pagina = new PaginadoResponse<NotificacionDto>([], 2, 10, 11);
        _readRepoMock.Setup(r => r.ListarAsync(UsuarioId, query, It.IsAny<CancellationToken>())).ReturnsAsync(pagina);

        // Act
        var resultado = await Listar().EjecutarAsync(query);

        // Assert
        resultado.Should().BeSameAs(pagina);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 51)]
    public async Task Listar_PaginacionInvalida_LanzaValidationSinConsultar(int pagina, int tamano)
    {
        // Act
        var act = () => Listar().EjecutarAsync(new ListarNotificacionesQuery { Pagina = pagina, TamanoPagina = tamano });

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        _readRepoMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ContarNoLeidas_DevuelveElContadorDelUsuarioActual()
    {
        // Arrange
        _readRepoMock.Setup(r => r.ContarNoLeidasAsync(UsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync(7);

        // Act
        var resultado = await new ContarNotificacionesNoLeidas(_readRepoMock.Object, _currentUserMock.Object)
            .EjecutarAsync();

        // Assert
        resultado.Should().Be(new ContadorNoLeidasResponse(7));
    }

    [Fact]
    public async Task MarcarLeida_NotificacionPropiaNoLeida_LaMarcaYGuarda()
    {
        // Arrange
        var notificacion = NuevaNotificacion();
        _writeRepoMock.Setup(r => r.ObtenerDelUsuarioAsync(notificacion.Id, UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(notificacion);

        // Act
        await MarcarLeida().EjecutarAsync(notificacion.Id);

        // Assert
        notificacion.LeidaEn.Should().Be(Ahora);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MarcarLeida_YaLeida_NoCambiaLaFechaNiGuarda()
    {
        // Arrange
        var notificacion = NuevaNotificacion();
        notificacion.MarcarLeida(Ahora.AddMinutes(-30));
        _writeRepoMock.Setup(r => r.ObtenerDelUsuarioAsync(notificacion.Id, UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(notificacion);

        // Act
        await MarcarLeida().EjecutarAsync(notificacion.Id);

        // Assert
        notificacion.LeidaEn.Should().Be(Ahora.AddMinutes(-30));
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MarcarLeida_InexistenteOAjena_LanzaNotFound()
    {
        // Arrange: el repositorio filtra por usuario, así que una ajena llega como null.
        _writeRepoMock.Setup(r => r.ObtenerDelUsuarioAsync(It.IsAny<Guid>(), UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Notificacion?)null);

        // Act
        var act = () => MarcarLeida().EjecutarAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LeerTodas_MarcaLasDelUsuarioActualConLaHoraActual()
    {
        // Act
        await new MarcarTodasNotificacionesLeidas(_writeRepoMock.Object, _currentUserMock.Object, _tiempo)
            .EjecutarAsync();

        // Assert
        _writeRepoMock.Verify(r => r.MarcarTodasLeidasAsync(UsuarioId, Ahora, It.IsAny<CancellationToken>()), Times.Once);
    }
}
