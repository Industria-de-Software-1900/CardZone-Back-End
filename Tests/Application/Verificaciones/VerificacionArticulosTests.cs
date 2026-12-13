using Application.Common.Interfaces;
using Application.Features.Catalogos.DTOs;
using Application.Features.Catalogos.Interfaces;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Notificaciones.Manejadores;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Publicaciones.Services;
using Application.Features.Verificaciones.DTOs;
using Application.Features.Verificaciones.Interfaces;
using Application.Features.Verificaciones.Services;
using Application.Features.Verificaciones.Validators;
using Core.Constants;
using Core.Entities;
using Core.Enums;
using Core.Events;
using Core.Exceptions;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Verificaciones;

/// <summary>HU-04.2: el vendedor pide verificar, el verificador toma la solicitud y registra el reporte.</summary>
public class VerificacionArticulosTests
{
    private static readonly Guid VendedorId = Guid.Parse("a0000000-0000-0000-0000-000000000004");
    private static readonly Guid VerificadorId = Guid.Parse("a0000000-0000-0000-0000-000000000003");
    private static readonly Guid OtroVerificadorId = Guid.NewGuid();
    private static readonly Guid PublicacionId = Guid.NewGuid();
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    private readonly Mock<IPublicacionWriteRepository> _publicaciones = new();
    private readonly Mock<ISolicitudVerificacionRepository> _solicitudes = new();
    private readonly Mock<IReporteVerificacionRepository> _reportes = new();
    private readonly Mock<IVerificacionesReadRepository> _lectura = new();
    private readonly Mock<ICatalogosPublicacionReadRepository> _catalogos = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IPublicadorEventos> _eventos = new();
    private readonly Publicacion _publicacion;
    private SolicitudVerificacion? _solicitudAgregada;
    private ReporteVerificacion? _reporteAgregado;

    public VerificacionArticulosTests()
    {
        _publicacion = new Publicacion
        {
            Id = PublicacionId,
            VendedorId = VendedorId,
            Titulo = "Charizard Base Set",
            TipoCondicion = "Carta",
            CondicionDeclarada = "LP",
            Estado = EstadosPublicacion.Activa
        };
        _publicaciones.Setup(r => r.ObtenerConDetalleAsync(PublicacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_publicacion);
        _solicitudes.Setup(r => r.Agregar(It.IsAny<SolicitudVerificacion>()))
            .Callback<SolicitudVerificacion>(s => _solicitudAgregada = s);
        _reportes.Setup(r => r.Agregar(It.IsAny<ReporteVerificacion>()))
            .Callback<ReporteVerificacion>(r => _reporteAgregado = r);
        _catalogos.Setup(c => c.ObtenerGuiaCondicionesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new CondicionDto("Carta", "NM", "Near Mint", "", null, 1),
                new CondicionDto("Carta", "LP", "Lightly Played", "", null, 2),
                new CondicionDto("Videojuego", "CIB", "Completo", "", null, 2)
            ]);
    }

    private void ComoUsuario(Guid usuarioId) =>
        _currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(usuarioId);

    private SolicitarVerificacion Solicitar()
    {
        ComoUsuario(VendedorId);
        return new SolicitarVerificacion(
            new ObtenedorPublicacionPropia(_publicaciones.Object, _currentUser.Object),
            _solicitudes.Object, _unitOfWork.Object, new FakeTimeProvider(Ahora));
    }

    private RegistrarReporteVerificacion Reportar(Guid? verificadorId = null)
    {
        ComoUsuario(verificadorId ?? VerificadorId);
        return new RegistrarReporteVerificacion(
            _solicitudes.Object, _reportes.Object, _publicaciones.Object, _catalogos.Object,
            new RegistrarReporteRequestValidator(), _currentUser.Object, _unitOfWork.Object,
            new FakeTimeProvider(Ahora), _eventos.Object);
    }

    private ObtenerDetalleVerificacion Detalle(Guid? verificadorId = null)
    {
        ComoUsuario(verificadorId ?? VerificadorId);
        return new ObtenerDetalleVerificacion(_solicitudes.Object, _lectura.Object, _currentUser.Object, _unitOfWork.Object);
    }

    private SolicitudVerificacion SolicitudExistente()
    {
        var solicitud = SolicitudVerificacion.Crear(PublicacionId, VendedorId, Ahora.AddDays(-1));
        _solicitudes.Setup(r => r.ObtenerAsync(solicitud.Id, It.IsAny<CancellationToken>())).ReturnsAsync(solicitud);
        return solicitud;
    }

    // ---- Solicitar (vendedor) ----

    [Fact]
    public async Task Solicitar_PublicacionActivaPropia_CreaSolicitudPendiente()
    {
        var resultado = await Solicitar().EjecutarAsync(PublicacionId);

        resultado.Should().Be(new EstadoVerificacionDto("Pendiente", null));
        _solicitudAgregada!.PublicacionId.Should().Be(PublicacionId);
        _solicitudAgregada.SolicitanteId.Should().Be(VendedorId);
        _solicitudAgregada.Estado.Should().Be(EstadoSolicitudVerificacion.Pendiente);
        _solicitudAgregada.CreadoEn.Should().Be(Ahora);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Solicitar_PublicacionPausada_LanzaConflicto()
    {
        _publicacion.Estado = EstadosPublicacion.Pausada;

        var accion = () => Solicitar().EjecutarAsync(PublicacionId);

        await accion.Should().ThrowAsync<ConflictoEstadoException>().WithMessage("*activa*");
        _solicitudes.Verify(r => r.Agregar(It.IsAny<SolicitudVerificacion>()), Times.Never);
    }

    [Fact]
    public async Task Solicitar_PublicacionAjena_LanzaForbidden()
    {
        _publicacion.VendedorId = Guid.NewGuid();

        var accion = () => Solicitar().EjecutarAsync(PublicacionId);

        await accion.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task Solicitar_ConSolicitudAbierta_LanzaConflicto()
    {
        _solicitudes.Setup(r => r.ExisteAbiertaAsync(PublicacionId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var accion = () => Solicitar().EjecutarAsync(PublicacionId);

        await accion.Should().ThrowAsync<ConflictoEstadoException>().WithMessage("*en curso*");
    }

    [Fact]
    public async Task Solicitar_YaVerificada_LanzaConflicto()
    {
        _publicacion.CondicionVerificada = "NM";

        var accion = () => Solicitar().EjecutarAsync(PublicacionId);

        await accion.Should().ThrowAsync<ConflictoEstadoException>().WithMessage("*ya está verificada*");
    }

    [Fact]
    public async Task Solicitar_TrasUnRechazo_PermiteNuevaSolicitud()
    {
        // Rechazada = la última quedó Resuelta (no abierta) y la publicación sin condición verificada.
        _solicitudes.Setup(r => r.ExisteAbiertaAsync(PublicacionId, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var resultado = await Solicitar().EjecutarAsync(PublicacionId);

        resultado.Estado.Should().Be("Pendiente");
        _solicitudAgregada.Should().NotBeNull();
    }

    // ---- Detalle (verificador) ----

    [Fact]
    public async Task Detalle_SolicitudPendiente_LaTomaEnRevisionYAsignada()
    {
        var solicitud = SolicitudExistente();
        var dto = new DetalleVerificacionDto(solicitud.Id, PublicacionId, "Charizard", null, "Carta", "LP", "EnRevision",
            solicitud.CreadoEn, new VendedorVerificacionDto(VendedorId, "PokeMaster99"), []);
        _lectura.Setup(r => r.ObtenerDetalleAsync(solicitud.Id, It.IsAny<CancellationToken>())).ReturnsAsync(dto);

        var resultado = await Detalle().EjecutarAsync(solicitud.Id);

        resultado.Should().Be(dto);
        solicitud.Estado.Should().Be(EstadoSolicitudVerificacion.EnRevision);
        solicitud.AsignadoA.Should().Be(VerificadorId);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Detalle_EnRevisionPorOtroVerificador_LanzaConflicto()
    {
        var solicitud = SolicitudExistente();
        solicitud.TomarEnRevision(OtroVerificadorId);

        var accion = () => Detalle().EjecutarAsync(solicitud.Id);

        await accion.Should().ThrowAsync<ConflictoEstadoException>().WithMessage("*Otro verificador*");
    }

    [Fact]
    public async Task Detalle_NoExiste_LanzaNotFound()
    {
        var accion = () => Detalle().EjecutarAsync(Guid.NewGuid());

        await accion.Should().ThrowAsync<NotFoundException>();
    }

    // ---- Reporte (verificador) ----

    [Fact]
    public async Task Reporte_Autentico_AsignaCondicionVerificadaYResuelve()
    {
        var solicitud = SolicitudExistente();

        await Reportar().EjecutarAsync(solicitud.Id, new RegistrarReporteRequest(true, "nm", "  Holograma original. "));

        solicitud.Estado.Should().Be(EstadoSolicitudVerificacion.Resuelta);
        solicitud.ResueltoEn.Should().Be(Ahora);
        solicitud.AsignadoA.Should().Be(VerificadorId);
        _publicacion.CondicionVerificada.Should().Be("NM");
        _reporteAgregado!.Autenticidad.Should().Be(Autenticidad.Autentico);
        _reporteAgregado.CondicionAsignada.Should().Be("NM");
        _reporteAgregado.Notas.Should().Be("Holograma original.");
        _reporteAgregado.SolicitudId.Should().Be(solicitud.Id);
        _reporteAgregado.VerificadorId.Should().Be(VerificadorId);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _eventos.Verify(e => e.PublicarAsync(
            new VerificacionResuelta(PublicacionId, VendedorId, "Charizard Base Set", true, null, Ahora),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Reporte_NoAutentico_RechazaConMotivoYGuardaCondicionDeclarada()
    {
        var solicitud = SolicitudExistente();

        await Reportar().EjecutarAsync(solicitud.Id, new RegistrarReporteRequest(false, null, "La tipografía no coincide."));

        _publicacion.CondicionVerificada.Should().BeNull();
        _reporteAgregado!.Autenticidad.Should().Be(Autenticidad.Falso);
        _reporteAgregado.CondicionAsignada.Should().Be("LP");
        _reporteAgregado.Notas.Should().Be("La tipografía no coincide.");
        _eventos.Verify(e => e.PublicarAsync(
            new VerificacionResuelta(PublicacionId, VendedorId, "Charizard Base Set", false, "La tipografía no coincide.", Ahora),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Reporte_CondicionDeOtroTipo_LanzaDomainException()
    {
        var solicitud = SolicitudExistente();

        var accion = () => Reportar().EjecutarAsync(solicitud.Id, new RegistrarReporteRequest(true, "CIB", null));

        await accion.Should().ThrowAsync<DomainException>().WithMessage("*CIB*");
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Reporte_RechazoConMotivoCorto_LanzaValidationException()
    {
        var accion = () => Reportar().EjecutarAsync(Guid.NewGuid(), new RegistrarReporteRequest(false, null, " falsa "));

        (await accion.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.PropertyName == "Observaciones");
    }

    [Fact]
    public async Task Reporte_AutenticoSinCondicion_LanzaValidationException()
    {
        var accion = () => Reportar().EjecutarAsync(Guid.NewGuid(), new RegistrarReporteRequest(true, null, null));

        (await accion.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.PropertyName == "CondicionVerificada");
    }

    [Fact]
    public async Task Reporte_ObservacionesDeMasDe500_LanzaValidationException()
    {
        var accion = () => Reportar().EjecutarAsync(
            Guid.NewGuid(), new RegistrarReporteRequest(true, "NM", new string('x', 501)));

        await accion.Should().ThrowAsync<ValidationException>().WithMessage("*500*");
    }

    [Fact]
    public async Task Reporte_SolicitudYaResuelta_LanzaConflicto()
    {
        var solicitud = SolicitudExistente();
        solicitud.Resolver(VerificadorId, Ahora.AddHours(-1));

        var accion = () => Reportar().EjecutarAsync(solicitud.Id, new RegistrarReporteRequest(true, "NM", null));

        await accion.Should().ThrowAsync<ConflictoEstadoException>().WithMessage("*Resuelta*");
        _reportes.Verify(r => r.Agregar(It.IsAny<ReporteVerificacion>()), Times.Never);
    }

    [Fact]
    public async Task Reporte_SolicitudDeOtroVerificador_LanzaConflicto()
    {
        var solicitud = SolicitudExistente();
        solicitud.TomarEnRevision(OtroVerificadorId);

        var accion = () => Reportar().EjecutarAsync(solicitud.Id, new RegistrarReporteRequest(true, "NM", null));

        await accion.Should().ThrowAsync<ConflictoEstadoException>();
    }

    // ---- Estado que ve el vendedor y aviso ----

    [Theory]
    [InlineData(EstadoSolicitudVerificacion.Pendiente, null, null, "Pendiente", null)]
    [InlineData(EstadoSolicitudVerificacion.EnRevision, null, null, "Pendiente", null)]
    [InlineData(EstadoSolicitudVerificacion.Resuelta, Autenticidad.Autentico, "ok", "Verificada", null)]
    [InlineData(EstadoSolicitudVerificacion.Resuelta, Autenticidad.Falso, "No es original", "Rechazada", "No es original")]
    public void Mapeo_EstadoDeLaSolicitud_SeTraduceParaElVendedor(
        EstadoSolicitudVerificacion estado, Autenticidad? autenticidad, string? notas, string esperado, string? motivo)
    {
        MapeoEstadoVerificacion.Desde(estado, autenticidad, notas)
            .Should().Be(new EstadoVerificacionDto(esperado, motivo));
    }

    [Fact]
    public void Mapeo_Cancelada_SinVerificacion()
    {
        MapeoEstadoVerificacion.Desde(EstadoSolicitudVerificacion.Cancelada, null, null).Should().BeNull();
    }

    [Fact]
    public async Task Notificar_Rechazo_AvisaAlVendedorConMotivoYEnlace()
    {
        var notificaciones = new Mock<INotificacionService>();
        SolicitudNotificacion? enviada = null;
        notificaciones.Setup(n => n.NotificarAsync(It.IsAny<SolicitudNotificacion>(), It.IsAny<CancellationToken>()))
            .Callback<SolicitudNotificacion, CancellationToken>((s, _) => enviada = s)
            .Returns(Task.CompletedTask);

        await new NotificarVerificacionResuelta(notificaciones.Object).ManejarAsync(
            new VerificacionResuelta(PublicacionId, VendedorId, "Charizard", false, "No es original", Ahora));

        enviada!.UsuarioId.Should().Be(VendedorId);
        enviada.Tipo.Should().Be(TiposNotificacion.VerificacionResuelta);
        enviada.Texto.Should().Contain("No es original");
        enviada.Enlace.Should().Be($"/publicaciones/{PublicacionId}");
    }
}
