using Application.Common.Interfaces;
using Application.Features.Bloqueos.Interfaces;
using Application.Features.Bloqueos.Services;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Mensajes.Services;
using Application.Features.Mensajes.Validators;
using Application.Features.Notificaciones.DTOs;
using Application.Features.Notificaciones.Interfaces;
using Application.Features.Notificaciones.Manejadores;
using Application.Features.Publicaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Events;
using Core.Exceptions;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace CardZone.Tests.Application.Mensajes;

/// <summary>HU-07.1: abrir el chat desde un anuncio, enviar texto o foto, historial y marca de leído.</summary>
public class ChatTests
{
    private static readonly Guid CompradorId = Guid.Parse("a0000000-0000-0000-0000-000000000007");
    private static readonly Guid VendedorId = Guid.Parse("a0000000-0000-0000-0000-000000000004");
    private static readonly Guid ExtranoId = Guid.NewGuid();
    private static readonly Guid PublicacionId = Guid.NewGuid();
    private static readonly DateTimeOffset Ahora = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);
    private static readonly byte[] BytesJpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01];

    private readonly Mock<IConversacionRepository> _conversaciones = new();
    private readonly Mock<IMensajeRepository> _mensajes = new();
    private readonly Mock<IConversacionesReadRepository> _lectura = new();
    private readonly Mock<IPublicacionWriteRepository> _publicaciones = new();
    private readonly Mock<IDifusorMensajesChat> _difusor = new();
    private readonly Mock<IPublicadorEventos> _eventos = new();
    private readonly Mock<IProcesadorImagenes> _procesador = new();
    private readonly Mock<IAlmacenamientoArchivos> _almacenamiento = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IBloqueoRepository> _bloqueos = new();
    private readonly Mock<IPalabrasRiesgoProvider> _palabrasRiesgo = new();
    private readonly FakeTimeProvider _tiempo = new(Ahora);
    private readonly Publicacion _publicacion;
    private readonly Conversacion _conversacion;
    private Conversacion? _conversacionAgregada;
    private Mensaje? _mensajeAgregado;

    public ChatTests()
    {
        _publicacion = new Publicacion { Id = PublicacionId, VendedorId = VendedorId, Estado = EstadosPublicacion.Activa };
        _publicaciones.Setup(r => r.ObtenerConDetalleAsync(PublicacionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_publicacion);

        _conversacion = Conversacion.Crear(PublicacionId, CompradorId, VendedorId, Ahora.AddDays(-1));
        _conversaciones.Setup(r => r.ObtenerAsync(_conversacion.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_conversacion);
        _conversaciones.Setup(r => r.Agregar(It.IsAny<Conversacion>()))
            .Callback<Conversacion>(c => _conversacionAgregada = c);
        _mensajes.Setup(r => r.Agregar(It.IsAny<Mensaje>())).Callback<Mensaje>(m => _mensajeAgregado = m);

        _procesador.Setup(p => p.ProcesarAsync(It.IsAny<Stream>(), It.IsAny<UsoImagen>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new ImagenProcesada(new MemoryStream([1, 2, 3]), "image/webp", ".webp"));
        _palabrasRiesgo.Setup(p => p.ObtenerActivasAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(["whatsapp", "deposito directo"]);

        _almacenamiento.Setup(a => a.SubirArchivoAsync(
                It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://cdn.cardzone.hn/chat/foto.webp");
    }

    private void ComoUsuario(Guid id) => _currentUser.Setup(c => c.ObtenerUsuarioIdObligatorio()).Returns(id);

    private AbrirConversacion Abrir(Guid usuarioId)
    {
        ComoUsuario(usuarioId);
        return new AbrirConversacion(_conversaciones.Object, _publicaciones.Object, new AbrirConversacionRequestValidator(),
            Verificador(), _currentUser.Object, _unitOfWork.Object, _tiempo);
    }

    private RegistradorMensajes Registrador() => new(
        _mensajes.Object, _unitOfWork.Object, _difusor.Object, _eventos.Object, NullLogger<RegistradorMensajes>.Instance);

    private VerificadorBloqueo Verificador() => new(_bloqueos.Object);

    private void ConBloqueo() =>
        _bloqueos.Setup(b => b.ExisteEntreAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

    private EnviarMensajeTexto EnviarTexto() => new(
        _conversaciones.Object, Registrador(), new EnviarMensajeTextoRequestValidator(), Verificador(),
        _palabrasRiesgo.Object, _tiempo);

    private EnviarMensajeFoto EnviarFoto(Guid usuarioId)
    {
        ComoUsuario(usuarioId);
        return new EnviarMensajeFoto(_conversaciones.Object, Registrador(), _procesador.Object, _almacenamiento.Object,
            _currentUser.Object, Verificador(), _tiempo);
    }

    // ---- Abrir conversación ----

    [Fact]
    public async Task Abrir_PublicacionActivaAjena_CreaConversacion()
    {
        var resultado = await Abrir(CompradorId).EjecutarAsync(new AbrirConversacionRequest(PublicacionId));

        resultado.Creada.Should().BeTrue();
        _conversacionAgregada!.Id.Should().Be(resultado.Id);
        _conversacionAgregada.CompradorId.Should().Be(CompradorId);
        _conversacionAgregada.VendedorId.Should().Be(VendedorId);
        _conversacionAgregada.CreadoEn.Should().Be(Ahora);
        _conversacionAgregada.UltimoMensajeEn.Should().BeNull();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Abrir_YaExistia_LaReutilizaSinCrear()
    {
        _conversaciones.Setup(r => r.ObtenerPorPublicacionYCompradorAsync(PublicacionId, CompradorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_conversacion);

        var resultado = await Abrir(CompradorId).EjecutarAsync(new AbrirConversacionRequest(PublicacionId));

        resultado.Should().Be(new AbrirConversacionResultado(_conversacion.Id, false));
        _conversaciones.Verify(r => r.Agregar(It.IsAny<Conversacion>()), Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Abrir_PublicacionPropia_LanzaDomainException()
    {
        var accion = () => Abrir(VendedorId).EjecutarAsync(new AbrirConversacionRequest(PublicacionId));

        await accion.Should().ThrowAsync<DomainException>().WithMessage("*propia*");
    }

    [Fact]
    public async Task Abrir_PublicacionPausada_LanzaDomainException()
    {
        _publicacion.Estado = EstadosPublicacion.Pausada;

        var accion = () => Abrir(CompradorId).EjecutarAsync(new AbrirConversacionRequest(PublicacionId));

        await accion.Should().ThrowAsync<DomainException>().WithMessage("*no está disponible*");
    }

    [Fact]
    public async Task Abrir_PublicacionEliminada_LanzaNotFound()
    {
        _publicacion.EliminadoEn = Ahora;

        var accion = () => Abrir(CompradorId).EjecutarAsync(new AbrirConversacionRequest(PublicacionId));

        await accion.Should().ThrowAsync<NotFoundException>();
    }

    // ---- Enviar texto (hub) ----

    [Fact]
    public async Task EnviarTexto_Participante_GuardaActualizaDifundeYPublicaEvento()
    {
        var dto = await EnviarTexto().EjecutarAsync(
            CompradorId, _conversacion.Id, new EnviarMensajeTextoRequest("  ¿Sigue disponible?  "));

        _mensajeAgregado!.Texto.Should().Be("¿Sigue disponible?");
        _mensajeAgregado.AutorId.Should().Be(CompradorId);
        _conversacion.UltimoMensajeEn.Should().Be(Ahora);
        dto.Should().Be(new MensajeDto(_mensajeAgregado.Id, _conversacion.Id, CompradorId, "¿Sigue disponible?", null, null, Ahora, false));
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _difusor.Verify(d => d.DifundirAsync(
            It.Is<IReadOnlyList<Guid>>(u => u.Count == 2 && u.Contains(CompradorId) && u.Contains(VendedorId)),
            dto, It.IsAny<CancellationToken>()), Times.Once);
        _eventos.Verify(e => e.PublicarAsync(
            new MensajeEnviado(_conversacion.Id, dto.Id, CompradorId, VendedorId, "¿Sigue disponible?", Ahora),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EnviarTexto_FallaLaEntregaEnVivo_ElMensajeQuedaGuardado()
    {
        _difusor.Setup(d => d.DifundirAsync(It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<MensajeDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("hub caído"));

        var dto = await EnviarTexto().EjecutarAsync(VendedorId, _conversacion.Id, new EnviarMensajeTextoRequest("Sí"));

        dto.Texto.Should().Be("Sí");
        _eventos.Verify(e => e.PublicarAsync(It.IsAny<MensajeEnviado>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task EnviarTexto_Vacio_LanzaValidationException(string? texto)
    {
        var accion = () => EnviarTexto().EjecutarAsync(CompradorId, _conversacion.Id, new EnviarMensajeTextoRequest(texto));

        await accion.Should().ThrowAsync<ValidationException>().WithMessage("*Escribe un mensaje*");
    }

    [Fact]
    public async Task EnviarTexto_DeMasDe1000_LanzaValidationException()
    {
        var accion = () => EnviarTexto().EjecutarAsync(
            CompradorId, _conversacion.Id, new EnviarMensajeTextoRequest(new string('a', 1001)));

        await accion.Should().ThrowAsync<ValidationException>().WithMessage("*1000*");
    }

    [Fact]
    public async Task EnviarTexto_NoParticipante_LanzaNotFound()
    {
        var accion = () => EnviarTexto().EjecutarAsync(ExtranoId, _conversacion.Id, new EnviarMensajeTextoRequest("hola"));

        await accion.Should().ThrowAsync<NotFoundException>();
        _mensajes.Verify(r => r.Agregar(It.IsAny<Mensaje>()), Times.Never);
    }

    // ---- Enviar foto ----

    [Fact]
    public async Task EnviarFoto_ImagenValida_SubeAChatYGuardaMensajeConFoto()
    {
        var dto = await EnviarFoto(CompradorId).EjecutarAsync(
            _conversacion.Id, new MemoryStream(BytesJpeg), "carta.jpg", "image/jpeg", BytesJpeg.Length);

        dto.FotoUrl.Should().Be("https://cdn.cardzone.hn/chat/foto.webp");
        dto.Texto.Should().BeNull();
        _almacenamiento.Verify(a => a.SubirArchivoAsync(
            It.IsAny<Stream>(), "carta.webp", "image/webp", $"chat/{_conversacion.Id}", It.IsAny<CancellationToken>()), Times.Once);
        _eventos.Verify(e => e.PublicarAsync(
            It.Is<MensajeEnviado>(m => m.Texto == null && m.DestinatarioId == VendedorId), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EnviarFoto_ArchivoQueNoEsImagen_LanzaDomainExceptionSinSubir()
    {
        var bytes = "hola mundo"u8.ToArray();

        var accion = () => EnviarFoto(CompradorId).EjecutarAsync(
            _conversacion.Id, new MemoryStream(bytes), "carta.jpg", "image/jpeg", bytes.Length);

        await accion.Should().ThrowAsync<DomainException>();
        _almacenamiento.Verify(a => a.SubirArchivoAsync(
            It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EnviarFoto_FallaElGuardado_BorraLaFotoSubida()
    {
        _unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("bd"));

        var accion = () => EnviarFoto(CompradorId).EjecutarAsync(
            _conversacion.Id, new MemoryStream(BytesJpeg), "carta.jpg", "image/jpeg", BytesJpeg.Length);

        await accion.Should().ThrowAsync<InvalidOperationException>();
        _almacenamiento.Verify(a => a.EliminarArchivoAsync("https://cdn.cardzone.hn/chat/foto.webp", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EnviarFoto_NoParticipante_LanzaNotFound()
    {
        var accion = () => EnviarFoto(ExtranoId).EjecutarAsync(
            _conversacion.Id, new MemoryStream(BytesJpeg), "carta.jpg", "image/jpeg", BytesJpeg.Length);

        await accion.Should().ThrowAsync<NotFoundException>();
    }

    // ---- HU-07.3: bloqueo y riesgo ----

    [Fact]
    public async Task EnviarTexto_ConPalabraDeRiesgo_SeEntregaMarcado()
    {
        var dto = await EnviarTexto().EjecutarAsync(
            VendedorId, _conversacion.Id, new EnviarMensajeTextoRequest("Escríbeme al WhatsApp y lo vemos"));

        _mensajeAgregado!.MarcadoRiesgo.Should().BeTrue();
        dto.MarcadoRiesgo.Should().BeTrue();
        _difusor.Verify(d => d.DifundirAsync(
            It.IsAny<IReadOnlyList<Guid>>(), It.Is<MensajeDto>(m => m.MarcadoRiesgo), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EnviarTexto_PalabraConAcentosYMayusculas_SeMarca()
    {
        var dto = await EnviarTexto().EjecutarAsync(
            CompradorId, _conversacion.Id, new EnviarMensajeTextoRequest("Te hago un DEPÓSITO   directo"));

        dto.MarcadoRiesgo.Should().BeTrue();
    }

    [Fact]
    public async Task EnviarTexto_TextoLimpio_NoSeMarca()
    {
        var dto = await EnviarTexto().EjecutarAsync(CompradorId, _conversacion.Id, new EnviarMensajeTextoRequest("¿Aceptas 2000?"));

        dto.MarcadoRiesgo.Should().BeFalse();
    }

    [Fact]
    public async Task EnviarTexto_ConBloqueo_LanzaUsuarioBloqueadoSinGuardar()
    {
        ConBloqueo();

        var accion = () => EnviarTexto().EjecutarAsync(CompradorId, _conversacion.Id, new EnviarMensajeTextoRequest("hola"));

        (await accion.Should().ThrowAsync<ReglaNegocioException>()).Which.Codigo.Should().Be("USUARIO_BLOQUEADO");
        _mensajes.Verify(r => r.Agregar(It.IsAny<Mensaje>()), Times.Never);
        _bloqueos.Verify(b => b.ExisteEntreAsync(CompradorId, VendedorId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EnviarFoto_ConBloqueo_LanzaUsuarioBloqueadoSinSubir()
    {
        ConBloqueo();

        var accion = () => EnviarFoto(VendedorId).EjecutarAsync(
            _conversacion.Id, new MemoryStream(BytesJpeg), "carta.jpg", "image/jpeg", BytesJpeg.Length);

        await accion.Should().ThrowAsync<ReglaNegocioException>().WithMessage("No puede enviar mensajes a este usuario.");
        _almacenamiento.Verify(a => a.SubirArchivoAsync(
            It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Abrir_ConBloqueoConElVendedor_LanzaUsuarioBloqueado()
    {
        ConBloqueo();

        var accion = () => Abrir(CompradorId).EjecutarAsync(new AbrirConversacionRequest(PublicacionId));

        (await accion.Should().ThrowAsync<ReglaNegocioException>()).Which.Codigo.Should().Be("USUARIO_BLOQUEADO");
        _conversaciones.Verify(r => r.Agregar(It.IsAny<Conversacion>()), Times.Never);
    }

    [Fact]
    public async Task Abrir_ConBloqueoPeroYaExistia_LaDevuelveParaVerElHistorial()
    {
        ConBloqueo();
        _conversaciones.Setup(r => r.ObtenerPorPublicacionYCompradorAsync(PublicacionId, CompradorId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_conversacion);

        var resultado = await Abrir(CompradorId).EjecutarAsync(new AbrirConversacionRequest(PublicacionId));

        resultado.Id.Should().Be(_conversacion.Id);
    }

    // ---- Historial, encabezado y leído ----

    [Fact]
    public async Task ListarMensajes_NoParticipante_LanzaNotFound()
    {
        ComoUsuario(ExtranoId);
        var caso = new ListarMensajes(_lectura.Object, new ListarMensajesQueryValidator(), _currentUser.Object);

        var accion = () => caso.EjecutarAsync(_conversacion.Id, new ListarMensajesQuery());

        await accion.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task ListarMensajes_LimiteFueraDeRango_LanzaValidationException()
    {
        ComoUsuario(CompradorId);
        var caso = new ListarMensajes(_lectura.Object, new ListarMensajesQueryValidator(), _currentUser.Object);

        var accion = () => caso.EjecutarAsync(_conversacion.Id, new ListarMensajesQuery { Limite = 500 });

        await accion.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task ListarMensajes_Participante_DevuelveElHistorialConElLimite()
    {
        ComoUsuario(CompradorId);
        _lectura.Setup(r => r.EsParticipanteAsync(_conversacion.Id, CompradorId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        IReadOnlyList<MensajeDto> historial = [new MensajeDto(Guid.NewGuid(), _conversacion.Id, VendedorId, "hola", null, null, Ahora, false)];
        _lectura.Setup(r => r.ListarMensajesAsync(_conversacion.Id, 100, It.IsAny<CancellationToken>())).ReturnsAsync(historial);
        var caso = new ListarMensajes(_lectura.Object, new ListarMensajesQueryValidator(), _currentUser.Object);

        (await caso.EjecutarAsync(_conversacion.Id, new ListarMensajesQuery())).Should().BeSameAs(historial);
    }

    [Fact]
    public async Task Obtener_NoParticipante_LanzaNotFound()
    {
        ComoUsuario(ExtranoId);

        var accion = () => new ObtenerConversacion(_lectura.Object, _currentUser.Object).EjecutarAsync(_conversacion.Id);

        await accion.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task MarcarLeida_Participante_MarcaLosDelOtro()
    {
        ComoUsuario(VendedorId);
        _lectura.Setup(r => r.EsParticipanteAsync(_conversacion.Id, VendedorId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await new MarcarConversacionLeida(_lectura.Object, _mensajes.Object, _currentUser.Object, _tiempo)
            .EjecutarAsync(_conversacion.Id);

        _mensajes.Verify(m => m.MarcarLeidosAsync(_conversacion.Id, VendedorId, Ahora, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MarcarLeida_NoParticipante_LanzaNotFound()
    {
        ComoUsuario(ExtranoId);

        var accion = () => new MarcarConversacionLeida(_lectura.Object, _mensajes.Object, _currentUser.Object, _tiempo)
            .EjecutarAsync(_conversacion.Id);

        await accion.Should().ThrowAsync<NotFoundException>();
        _mensajes.Verify(m => m.MarcarLeidosAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---- Aviso al destinatario ----

    [Theory]
    [InlineData("¿Sigue disponible?", "¿Sigue disponible?")]
    [InlineData(null, "Te enviaron una foto.")]
    public async Task Notificar_MensajeNuevo_AvisaAlDestinatarioConVistaPreviaYEnlace(string? texto, string esperado)
    {
        var notificaciones = new Mock<INotificacionService>();
        SolicitudNotificacion? enviada = null;
        notificaciones.Setup(n => n.NotificarAsync(It.IsAny<SolicitudNotificacion>(), It.IsAny<CancellationToken>()))
            .Callback<SolicitudNotificacion, CancellationToken>((s, _) => enviada = s)
            .Returns(Task.CompletedTask);

        await new NotificarMensajeNuevo(notificaciones.Object).ManejarAsync(
            new MensajeEnviado(_conversacion.Id, Guid.NewGuid(), CompradorId, VendedorId, texto, Ahora));

        enviada.Should().Be(new SolicitudNotificacion(
            VendedorId, TiposNotificacion.MensajeNuevo, "Nuevo mensaje", esperado, $"/conversaciones/{_conversacion.Id}"));
    }

    [Fact]
    public async Task Notificar_TextoLargo_SeRecortaA120()
    {
        var notificaciones = new Mock<INotificacionService>();
        SolicitudNotificacion? enviada = null;
        notificaciones.Setup(n => n.NotificarAsync(It.IsAny<SolicitudNotificacion>(), It.IsAny<CancellationToken>()))
            .Callback<SolicitudNotificacion, CancellationToken>((s, _) => enviada = s)
            .Returns(Task.CompletedTask);

        await new NotificarMensajeNuevo(notificaciones.Object).ManejarAsync(
            new MensajeEnviado(_conversacion.Id, Guid.NewGuid(), CompradorId, VendedorId, new string('x', 500), Ahora));

        enviada!.Texto.Should().HaveLength(120).And.EndWith("…");
    }
}
