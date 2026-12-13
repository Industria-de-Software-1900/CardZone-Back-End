using Application.Common.Interfaces;
using Application.Features.Bloqueos.DTOs;
using Application.Features.Bloqueos.Interfaces;
using Core.Entities;
using Core.Exceptions;
using FluentValidation;

namespace Application.Features.Bloqueos.Services;

/// <summary>HU-07.3: bloquea a un usuario. Repetirlo no falla.</summary>
public class BloquearUsuario : IBloquearUsuario
{
    private readonly IBloqueoRepository _repository;
    private readonly IValidator<BloquearUsuarioRequest> _validator;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    public BloquearUsuario(
        IBloqueoRepository repository,
        IValidator<BloquearUsuarioRequest> validator,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _validator = validator;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    public async Task EjecutarAsync(BloquearUsuarioRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        var bloqueo = Bloqueo.Crear(usuarioId, request.UsuarioId, _timeProvider.GetUtcNow());

        if (await _repository.ObtenerAsync(usuarioId, request.UsuarioId, cancellationToken) is not null)
            return;

        if (!await _repository.UsuarioExisteAsync(request.UsuarioId, cancellationToken))
            throw new NotFoundException($"No se encontró el usuario '{request.UsuarioId}'.");

        _repository.Agregar(bloqueo);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
