using Application.Common.Interfaces;
using Application.Features.Bloqueos.Interfaces;
using Application.Features.Mensajes.DTOs;
using Application.Features.Mensajes.Interfaces;
using Application.Features.Publicaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Mensajes.Services;

/// <summary>
/// HU-07.1: el comprador abre el chat desde un anuncio activo. Si ya conversaba sobre esa publicación, se reutiliza.
/// </summary>
public class AbrirConversacion : IAbrirConversacion
{
    private readonly IConversacionRepository _conversaciones;
    private readonly IPublicacionWriteRepository _publicaciones;
    private readonly IValidator<AbrirConversacionRequest> _validator;
    private readonly IVerificadorBloqueo _bloqueos;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public AbrirConversacion(
        IConversacionRepository conversaciones,
        IPublicacionWriteRepository publicaciones,
        IValidator<AbrirConversacionRequest> validator,
        IVerificadorBloqueo bloqueos,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _conversaciones = conversaciones;
        _publicaciones = publicaciones;
        _validator = validator;
        _bloqueos = bloqueos;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task<AbrirConversacionResultado> EjecutarAsync(
        AbrirConversacionRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var compradorId = _currentUser.ObtenerUsuarioIdObligatorio();

        var existente = await _conversaciones.ObtenerPorPublicacionYCompradorAsync(
            request.PublicacionId, compradorId, cancellationToken);
        if (existente is not null)
            return new AbrirConversacionResultado(existente.Id, false);

        var publicacion = await _publicaciones.ObtenerConDetalleAsync(request.PublicacionId, cancellationToken);
        if (publicacion is null || publicacion.EstaEliminada())
            throw new NotFoundException($"No se encontró la publicación '{request.PublicacionId}'.");

        if (publicacion.Estado != EstadosPublicacion.Activa)
            throw new DomainException("Esta publicación no está disponible para iniciar una conversación.");

        // HU-07.3: no se abren conversaciones nuevas con un bloqueo de por medio (las existentes se siguen viendo).
        if (publicacion.VendedorId != compradorId)
            await _bloqueos.ValidarSinBloqueoAsync(compradorId, publicacion.VendedorId, cancellationToken);

        var conversacion = Conversacion.Crear(
            publicacion.Id, compradorId, publicacion.VendedorId, _timeProvider.GetUtcNow());
        _conversaciones.Agregar(conversacion);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AbrirConversacionResultado(conversacion.Id, true);
    }
}
