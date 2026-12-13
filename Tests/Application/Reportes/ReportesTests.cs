using Application.Common.Interfaces;
using Application.Features.Reportes.DTOs;
using Application.Features.Reportes.Interfaces;
using Application.Features.Reportes.Services;
using Application.Features.Reportes.Validators;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Reportes;

/// <summary>HU-08.2: crear reportes de estafas y contenido indebido.</summary>
public class ReportesTests
{
    private static readonly Guid AutorId = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    private static readonly Guid OtroUsuarioId = Guid.Parse("a0000000-0000-0000-0000-000000000002");
    private static readonly Guid PublicacionId = Guid.Parse("b0000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly Mock<IReporteRepository> _repository = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private Reporte? _agregado;

    public ReportesTests()
    {
        _currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(AutorId);
        _repository.Setup(r => r.UsuarioExisteAsync(OtroUsuarioId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _repository.Setup(r => r.ObtenerVendedorPublicacionVigenteAsync(PublicacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(OtroUsuarioId);
        _repository.Setup(r => r.Agregar(It.IsAny<Reporte>())).Callback<Reporte>(r => _agregado = r);
    }

    private CrearReporte Servicio() => new(
        new CrearReporteRequestValidator(), _repository.Object, _currentUser.Object, _unitOfWork.Object,
        new FakeTimeProvider(Ahora));

    private void NoSeGuardoNada()
    {
        _repository.Verify(r => r.Agregar(It.IsAny<Reporte>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---- Creación: queda Pendiente ----

    [Fact]
    public async Task Crear_ReporteContraUsuario_QuedaPendienteConLosDatosEnviados()
    {
        var respuesta = await Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Usuario, OtroUsuarioId, MotivosReporte.Estafa, "  No entregó el artículo  "));

        _agregado.Should().NotBeNull();
        _agregado!.AutorId.Should().Be(AutorId);
        _agregado.TipoObjetivo.Should().Be(TiposObjetivoReporte.Usuario);
        _agregado.ObjetivoId.Should().Be(OtroUsuarioId);
        _agregado.Motivo.Should().Be(MotivosReporte.Estafa);
        _agregado.Comentario.Should().Be("No entregó el artículo");
        _agregado.Estado.Should().Be(EstadosReporte.Pendiente);
        _agregado.ResueltoPor.Should().BeNull();
        _agregado.ResueltoEn.Should().BeNull();
        _agregado.CreadoEn.Should().Be(Ahora);

        respuesta.Id.Should().Be(_agregado.Id);
        respuesta.Estado.Should().Be(EstadosReporte.Pendiente);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Crear_ReporteContraPublicacionAjena_QuedaPendiente()
    {
        var respuesta = await Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Publicacion, PublicacionId, MotivosReporte.ArticuloFalso, null));

        _agregado!.TipoObjetivo.Should().Be(TiposObjetivoReporte.Publicacion);
        _agregado.ObjetivoId.Should().Be(PublicacionId);
        _agregado.Comentario.Should().BeNull();
        respuesta.Estado.Should().Be(EstadosReporte.Pendiente);
    }

    [Fact]
    public async Task Crear_TipoYMotivoEnOtraCapitalizacion_SeNormalizanAlValorDeLaBase()
    {
        await Servicio().EjecutarAsync(new CrearReporteRequest("usuario", OtroUsuarioId, "inapropiado", null));

        _agregado!.TipoObjetivo.Should().Be(TiposObjetivoReporte.Usuario);
        _agregado.Motivo.Should().Be(MotivosReporte.Inapropiado);
    }

    [Fact]
    public async Task Crear_OtroAutorContraElMismoObjetivo_NoEsDuplicado()
    {
        // El duplicado se consulta por (autor, tipo, objetivo): lo que otra persona haya reportado no bloquea.
        _repository.Setup(r => r.ExisteAbiertoAsync(OtroUsuarioId, TiposObjetivoReporte.Usuario, OtroUsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Usuario, OtroUsuarioId, MotivosReporte.Estafa, null));

        _agregado.Should().NotBeNull();
        _repository.Verify(r => r.ExisteAbiertoAsync(
            AutorId, TiposObjetivoReporte.Usuario, OtroUsuarioId, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ---- 409: máximo un reporte abierto por autor y objetivo ----

    [Fact]
    public async Task Crear_YaHayReporteAbiertoDelAutorContraElObjetivo_LanzaConflictoYNoGuarda()
    {
        _repository.Setup(r => r.ExisteAbiertoAsync(AutorId, TiposObjetivoReporte.Usuario, OtroUsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var accion = () => Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Usuario, OtroUsuarioId, MotivosReporte.PerfilFalso, null));

        (await accion.Should().ThrowAsync<ConflictoEstadoException>())
            .Which.Codigo.Should().Be(ConflictoEstadoException.ReporteAbierto);
        NoSeGuardoNada();
    }

    [Fact]
    public async Task Crear_ReporteAbiertoContraPublicacion_LanzaConflicto()
    {
        _repository.Setup(r => r.ExisteAbiertoAsync(AutorId, TiposObjetivoReporte.Publicacion, PublicacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var accion = () => Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Publicacion, PublicacionId, MotivosReporte.Estafa, null));

        (await accion.Should().ThrowAsync<ConflictoEstadoException>())
            .Which.Codigo.Should().Be(ConflictoEstadoException.ReporteAbierto);
        NoSeGuardoNada();
    }

    // ---- 400: no se puede reportar a uno mismo ----

    [Fact]
    public async Task Crear_ReportarseAUnoMismo_LanzaDomainExceptionYNoGuarda()
    {
        var accion = () => Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Usuario, AutorId, MotivosReporte.Estafa, null));

        await accion.Should().ThrowAsync<DomainException>().WithMessage("*a ti mismo*");
        NoSeGuardoNada();
    }

    [Fact]
    public async Task Crear_ReportarLaPropiaPublicacion_LanzaDomainExceptionYNoGuarda()
    {
        _repository.Setup(r => r.ObtenerVendedorPublicacionVigenteAsync(PublicacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(AutorId);

        var accion = () => Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Publicacion, PublicacionId, MotivosReporte.Inapropiado, null));

        await accion.Should().ThrowAsync<DomainException>().WithMessage("*propia publicación*");
        NoSeGuardoNada();
    }

    [Fact]
    public async Task Crear_ReportarseAUnoMismo_EsDomainExceptionYNoConflictoNiNotFound()
    {
        var accion = () => Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Usuario, AutorId, MotivosReporte.Estafa, null));

        var excepcion = (await accion.Should().ThrowAsync<DomainException>()).Which;
        excepcion.Should().NotBeOfType<NotFoundException>().And.NotBeOfType<ConflictoEstadoException>();
        _repository.Verify(r => r.UsuarioExisteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---- 404: el objetivo debe existir ----

    [Fact]
    public async Task Crear_UsuarioInexistente_LanzaNotFound()
    {
        var accion = () => Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Usuario, Guid.NewGuid(), MotivosReporte.Estafa, null));

        await accion.Should().ThrowAsync<NotFoundException>();
        NoSeGuardoNada();
    }

    [Fact]
    public async Task Crear_PublicacionInexistenteOEliminada_LanzaNotFound()
    {
        _repository.Setup(r => r.ObtenerVendedorPublicacionVigenteAsync(PublicacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid?)null);

        var accion = () => Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Publicacion, PublicacionId, MotivosReporte.Estafa, null));

        await accion.Should().ThrowAsync<NotFoundException>();
        NoSeGuardoNada();
    }

    // ---- 400: validación de la solicitud ----

    [Theory]
    [InlineData("Pedido", "Estafa")]
    [InlineData("", "Estafa")]
    [InlineData("Usuario", "Spam")]
    [InlineData("Usuario", "")]
    public async Task Crear_TipoOMotivoInvalido_LanzaValidacion(string tipo, string motivo)
    {
        var accion = () => Servicio().EjecutarAsync(new CrearReporteRequest(tipo, OtroUsuarioId, motivo, null));

        await accion.Should().ThrowAsync<ValidationException>();
        NoSeGuardoNada();
    }

    [Fact]
    public async Task Crear_ObjetivoVacio_LanzaValidacion()
    {
        var accion = () => Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Usuario, Guid.Empty, MotivosReporte.Estafa, null));

        await accion.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Crear_ComentarioDeMasDe500Caracteres_LanzaValidacion()
    {
        var accion = () => Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Usuario, OtroUsuarioId, MotivosReporte.Estafa, new string('a', Reporte.ComentarioMaximo + 1)));

        await accion.Should().ThrowAsync<ValidationException>();
        NoSeGuardoNada();
    }

    [Fact]
    public async Task Crear_ComentarioDeExactamente500Caracteres_EsValido()
    {
        await Servicio().EjecutarAsync(new CrearReporteRequest(
            TiposObjetivoReporte.Usuario, OtroUsuarioId, MotivosReporte.Estafa, new string('a', Reporte.ComentarioMaximo)));

        _agregado.Should().NotBeNull();
    }
}
