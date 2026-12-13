using Application.Common.Interfaces;
using Application.Features.Publicaciones.Interfaces;
using Application.Features.Usuarios.DTOs;
using Application.Features.Usuarios.Interfaces;
using Core.Exceptions;
using Core.Rules;

namespace Application.Features.Usuarios.Services;

public class ObtenerMiCuenta : IObtenerMiCuenta
{
    private readonly ICurrentUserService _currentUser;
    private readonly IIdentityService _identityService;
    private readonly ICupoPublicacionesReadRepository _cupoRepository;

    public ObtenerMiCuenta(
        ICurrentUserService currentUser,
        IIdentityService identityService,
        ICupoPublicacionesReadRepository cupoRepository)
    {
        _currentUser = currentUser;
        _identityService = identityService;
        _cupoRepository = cupoRepository;
    }

    public async Task<MiCuentaResponse> EjecutarAsync(CancellationToken cancellationToken = default)
    {
        var usuarioId = _currentUser.ObtenerUsuarioIdObligatorio();

        var usuario = await _identityService.ObtenerPorIdAsync(usuarioId, cancellationToken)
            ?? throw new UnauthorizedException("El usuario autenticado no existe.");
        var cupo = await _cupoRepository.ObtenerCupoAsync(usuarioId, cancellationToken)
            ?? throw new UnauthorizedException("El usuario autenticado no existe.");

        return new MiCuentaResponse(
            usuario.Id,
            usuario.NombreUsuario,
            usuario.Correo,
            usuario.FotoUrl,
            cupo.Plan.ToString(),
            cupo.Activas,
            LimitePublicaciones.Restantes(cupo.Plan, cupo.Activas));
    }
}
