using System;
using Application.Common.Interfaces;
using Application.Features.Usuarios.DTOs;
using Application.Features.Usuarios.Interfaces;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Usuarios.Services;

public class ActualizarPerfilPropio: IActualizarPerfilPropio
{
    private readonly ICurrentUserService _currentUser;
    private readonly IPerfilUsuarioWriteService _writeService;
    private readonly IPerfilUsuarioReadRepository _readRepository;
    private readonly IValidator<ActualizarPerfilRequest> _validator;

    public ActualizarPerfilPropio(
        ICurrentUserService currentUser,
        IPerfilUsuarioWriteService writeService,
        IPerfilUsuarioReadRepository readRepository,
        IValidator<ActualizarPerfilRequest> validator)
    {
        _currentUser = currentUser;
        _writeService = writeService;
        _readRepository = readRepository;
        _validator = validator;
    }

    public async Task<PerfilPublicoResponse> EjecutarAsync(
        ActualizarPerfilRequest request,
        CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        var nombreLimpio = request.NombreUsuario.Trim();
        var ciudadLimpia = request.Ciudad.Trim();
        var descripcionLimpia = string.IsNullOrWhiteSpace(request.Descripcion)
            ? null
            : request.Descripcion.Trim();

        var (exitoso, error) = await _writeService.ActualizarDatosBasicosAsync(
            usuarioId,
            nombreLimpio,
            ciudadLimpia,
            descripcionLimpia,
            cancellationToken);

        if (!exitoso)
        {
            throw new DomainException(error ?? "No se pudo actualizar el perfil.");
        }

        return await _readRepository.ObtenerPerfilPublicoAsync(usuarioId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado tras actualizar el perfil.");
    }
}
