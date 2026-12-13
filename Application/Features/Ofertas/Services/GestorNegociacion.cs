using Application.Common.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Application.Features.Publicaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Events;
using Core.Exceptions;
using Core.Rules;

namespace Application.Features.Ofertas.Services;

/// <summary>
/// Respuestas a una oferta en una transacción con la conversación bloqueada (FOR UPDATE): dos respuestas
/// simultáneas se ejecutan una tras otra. Si la ronda vigente ya venció (R8), se guarda como Vencida con su
/// mensaje de sistema y la acción se rechaza con 409 OfertaVencida.
/// </summary>
public class GestorNegociacion : IGestorNegociacion
{
    public const string TextoVencida = "La oferta venció sin respuesta";

    private readonly IOfertaRepository _ofertas;
    private readonly IOfertasReadRepository _lectura;
    private readonly IPublicacionWriteRepository _publicaciones;
    private readonly IMensajesSistemaOferta _mensajesSistema;
    private readonly IPublicadorEventos _eventos;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public GestorNegociacion(
        IOfertaRepository ofertas,
        IOfertasReadRepository lectura,
        IPublicacionWriteRepository publicaciones,
        IMensajesSistemaOferta mensajesSistema,
        IPublicadorEventos eventos,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _ofertas = ofertas;
        _lectura = lectura;
        _publicaciones = publicaciones;
        _mensajesSistema = mensajesSistema;
        _eventos = eventos;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<OfertaDto> ResponderAsync(Guid ofertaId, AccionOferta accion, CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();
        var conversacionId = await _lectura.ObtenerConversacionDeOfertaAsync(ofertaId, cancellationToken)
            ?? throw OfertaNoEncontrada(ofertaId);

        Conversacion? conversacion = null;
        Mensaje? mensaje = null;
        Guid raizId = Guid.Empty;
        OfertaActualizada? evento = null;
        var vencio = false;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            mensaje = null;
            evento = null;
            vencio = false;

            conversacion = await _ofertas.BloquearConversacionAsync(conversacionId, ct)
                ?? throw OfertaNoEncontrada(ofertaId);
            if (!conversacion.EsParticipante(usuarioId))
                throw new ForbiddenException("Solo el comprador y el vendedor pueden ver o responder esta oferta.");

            var filas = await _ofertas.ListarPorConversacionAsync(conversacionId, ct);
            var negociacion = NegociacionOferta.Armar(filas, conversacion.CompradorId, conversacion.VendedorId)
                .FirstOrDefault(n => n.Contiene(ofertaId)) ?? throw OfertaNoEncontrada(ofertaId);
            raizId = negociacion.Raiz.Id;
            var ahora = _timeProvider.GetUtcNow();

            if (negociacion.EstaVencida(ahora))
            {
                negociacion.Ultima.Vencer(ahora);
                var quienNoRespondio = conversacion.OtroParticipante(negociacion.Ultima.AutorId);
                mensaje = _mensajesSistema.Agregar(conversacion, quienNoRespondio, TextoVencida, ahora);
                await _unitOfWork.SaveChangesAsync(ct);
                vencio = true;
                return;
            }

            var publicacion = await _publicaciones.ObtenerConDetalleAsync(conversacion.PublicacionId, ct)
                ?? throw new NotFoundException("No existe la publicación de esta oferta.");

            var resultado = accion(new ContextoAccionOferta(negociacion, conversacion, publicacion, usuarioId, ahora));
            if (resultado.TextoSistema is null)
                return;

            if (resultado.NuevaRonda is not null)
                _ofertas.Agregar(resultado.NuevaRonda);

            mensaje = _mensajesSistema.Agregar(conversacion, usuarioId, resultado.TextoSistema, ahora);
            if (resultado.AccionEvento is not null)
            {
                evento = new OfertaActualizada(
                    raizId, conversacionId, usuarioId, conversacion.OtroParticipante(usuarioId),
                    resultado.AccionEvento, resultado.Monto, ahora);
            }

            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        if (mensaje is not null)
            await _mensajesSistema.DifundirAsync(conversacion!, mensaje, raizId);

        if (vencio)
            throw NegociacionOferta.Conflicto(CodigosOferta.OfertaVencida, "La oferta venció sin respuesta.");

        if (evento is not null)
            await _eventos.PublicarAsync(evento, CancellationToken.None);

        return await LectorOfertas.ObtenerAsync(_lectura, conversacionId, raizId, _timeProvider.GetUtcNow(), cancellationToken);
    }

    /// <summary>R1: solo se negocia sobre publicaciones activas de venta.</summary>
    public static void ValidarPublicacionNegociable(Publicacion publicacion)
    {
        if (publicacion.EstaEliminada()
            || publicacion.Estado != EstadosPublicacion.Activa
            || publicacion.Modalidad == ModalidadesPublicacion.Trade
            || publicacion.Precio is null)
        {
            throw NegociacionOferta.Conflicto(
                CodigosOferta.PublicacionNoActiva, "Esta publicación ya no está disponible para ofertas.");
        }
    }

    public static NotFoundException OfertaNoEncontrada(Guid ofertaId) => new($"No se encontró la oferta '{ofertaId}'.");
}
