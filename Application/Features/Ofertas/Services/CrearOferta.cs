using Application.Common.Interfaces;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Ofertas.DTOs;
using Application.Features.Ofertas.Interfaces;
using Application.Features.Publicaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Events;
using Core.Exceptions;
using Core.Rules;
using FluentValidation;

namespace Application.Features.Ofertas.Services;

/// <summary>
/// HU-07.2: el comprador ofrece otro precio (R1–R5). Abre o reutiliza la conversación con el vendedor (respeta
/// los bloqueos de HU-07.3) y deja una sola negociación abierta por conversación: si la anterior venció, la cierra.
/// </summary>
public class CrearOferta : ICrearOferta
{
    private readonly IValidator<CrearOfertaRequest> _validator;
    private readonly IPublicacionWriteRepository _publicaciones;
    private readonly IAbrirConversacion _abrirConversacion;
    private readonly IOfertaRepository _ofertas;
    private readonly IOfertasReadRepository _lectura;
    private readonly IMensajesSistemaOferta _mensajesSistema;
    private readonly IPublicadorEventos _eventos;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public CrearOferta(
        IValidator<CrearOfertaRequest> validator,
        IPublicacionWriteRepository publicaciones,
        IAbrirConversacion abrirConversacion,
        IOfertaRepository ofertas,
        IOfertasReadRepository lectura,
        IMensajesSistemaOferta mensajesSistema,
        IPublicadorEventos eventos,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _validator = validator;
        _publicaciones = publicaciones;
        _abrirConversacion = abrirConversacion;
        _ofertas = ofertas;
        _lectura = lectura;
        _mensajesSistema = mensajesSistema;
        _eventos = eventos;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<OfertaDto> EjecutarAsync(CrearOfertaRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var compradorId = _currentUser.ObtenerUsuarioIdObligatorio();

        var publicacion = await _publicaciones.ObtenerConDetalleAsync(request.PublicacionId, cancellationToken);
        if (publicacion is null || publicacion.EstaEliminada())
            throw new NotFoundException($"No se encontró la publicación '{request.PublicacionId}'.");

        if (publicacion.PerteneceA(compradorId))
            throw new ForbiddenException("No puedes ofertar en tu propio anuncio.");

        GestorNegociacion.ValidarPublicacionNegociable(publicacion);

        var error = MontosOferta.ValidarOferta(request.Monto, publicacion.Precio!.Value);
        if (error is not null)
            throw ContraofertarOferta.ErrorMonto(error);

        var conversacionId = (await _abrirConversacion.EjecutarAsync(
            new AbrirConversacionRequest(publicacion.Id), cancellationToken)).Id;

        Conversacion? conversacion = null;
        Oferta? oferta = null;
        var mensajes = new List<(Mensaje Mensaje, Guid OfertaId)>();

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            mensajes.Clear();
            conversacion = await _ofertas.BloquearConversacionAsync(conversacionId, ct)
                ?? throw new NotFoundException("No se encontró la conversación.");
            var ahora = _timeProvider.GetUtcNow();

            var filas = await _ofertas.ListarPorConversacionAsync(conversacionId, ct);
            var ultima = NegociacionOferta.Armar(filas, conversacion.CompradorId, conversacion.VendedorId).LastOrDefault();

            if (ultima is not null && ultima.EstaVencida(ahora))
            {
                ultima.Ultima.Vencer(ahora);
                var quienNoRespondio = conversacion.OtroParticipante(ultima.Ultima.AutorId);
                mensajes.Add((_mensajesSistema.Agregar(conversacion, quienNoRespondio, GestorNegociacion.TextoVencida, ahora),
                    ultima.Raiz.Id));
            }
            else if (ultima is not null && ultima.EstaAbierta(ahora))
            {
                throw new ConflictoEstadoException(
                    CodigosOferta.OfertaActivaExistente,
                    "Ya tiene una oferta en curso para esta publicación.",
                    new Dictionary<string, object?> { ["conversacionId"] = conversacionId });
            }

            oferta = Oferta.Crear(conversacionId, compradorId, request.Monto, null, ahora);
            _ofertas.Agregar(oferta);
            mensajes.Add((_mensajesSistema.Agregar(
                conversacion, compradorId, $"Ofreció {MontosOferta.Lempiras(request.Monto)}", ahora), oferta.Id));

            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        foreach (var (mensaje, ofertaId) in mensajes)
            await _mensajesSistema.DifundirAsync(conversacion!, mensaje, ofertaId);

        await _eventos.PublicarAsync(new OfertaActualizada(
            oferta!.Id, conversacionId, compradorId, conversacion!.VendedorId,
            OfertaActualizada.Ofrecida, oferta.Monto, oferta.CreadaEn), CancellationToken.None);

        return await LectorOfertas.ObtenerAsync(_lectura, conversacionId, oferta.Id, _timeProvider.GetUtcNow(), cancellationToken);
    }
}
