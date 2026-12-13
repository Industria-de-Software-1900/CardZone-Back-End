using Application.Common.Interfaces;
using Application.Features.Dispositivos.DTOs;
using Application.Features.Dispositivos.Interfaces;
using Application.Features.Notificaciones.Interfaces;
using Core.Constants;
using Core.Entities;
using FluentValidation;

namespace Application.Features.Dispositivos.Services;

public class GestionarDispositivos : IGestionarDispositivos
{
    private readonly IValidator<RegistrarDispositivoRequest> _validadorRegistrar;
    private readonly IValidator<QuitarDispositivoRequest> _validadorQuitar;
    private readonly IDispositivoRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;

    public GestionarDispositivos(
        IValidator<RegistrarDispositivoRequest> validadorRegistrar,
        IValidator<QuitarDispositivoRequest> validadorQuitar,
        IDispositivoRepository repository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        TimeProvider timeProvider)
    {
        _validadorRegistrar = validadorRegistrar;
        _validadorQuitar = validadorQuitar;
        _repository = repository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task RegistrarAsync(RegistrarDispositivoRequest request, CancellationToken cancellationToken = default)
    {
        await _validadorRegistrar.ValidateAndThrowAsync(request, cancellationToken);
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        var token = request.Token.Trim();
        var plataforma = PlataformasDispositivo.Todas.First(
            p => string.Equals(p, request.Plataforma, StringComparison.OrdinalIgnoreCase));
        var ahora = _timeProvider.GetUtcNow();

        var existente = await _repository.ObtenerPorTokenAsync(token, cancellationToken);
        if (existente is null)
            _repository.Agregar(DispositivoUsuario.Crear(usuarioId, token, plataforma, ahora));
        else
            existente.Registrar(usuarioId, plataforma, ahora); // el token es único: si cambió de dueño, pasa al usuario actual

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task QuitarAsync(QuitarDispositivoRequest request, CancellationToken cancellationToken = default)
    {
        await _validadorQuitar.ValidateAndThrowAsync(request, cancellationToken);
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        var existente = await _repository.ObtenerPorTokenAsync(request.Token.Trim(), cancellationToken);

        // Un token ajeno se trata igual que uno inexistente: nadie puede quitar los dispositivos de otro.
        if (existente is null || existente.UsuarioId != usuarioId)
            return;

        _repository.Eliminar(existente);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
