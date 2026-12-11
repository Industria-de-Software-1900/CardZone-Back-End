using System;
using System.Net;
using System.Security.Claims;
using Application.Common.Interfaces;

namespace API.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? UsuarioId
    {
        get
        {
            var claim = _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(claim, out var id) ? id : null;
        }
    }

    public IPAddress? DireccionIp => _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress;

    public Guid ObtenerUsuarioIdObligatorio()
    {
        return UsuarioId ?? throw new UnauthorizedAccessException("No se pudo identificar al usuario autenticado.");
    }
}
