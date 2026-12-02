using System;
using System.Security.Claims;
using Application.Features.Verificacion.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace API.Authorization;

public  sealed class ContactoVerificadoRequirement: IAuthorizationRequirement;

public class ContactoVerificadoHandler : AuthorizationHandler<ContactoVerificadoRequirement>
{
    private readonly IVerificacionContactoRepository _repository;

    public ContactoVerificadoHandler(IVerificacionContactoRepository repository)
    {
        _repository = repository;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ContactoVerificadoRequirement requirement)
    {
        var claimId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(claimId, out var usuarioId))
        {
            return;
        }

        var estado = await _repository.ObtenerEstadoContactoAsync(usuarioId);
        if (estado is not null && estado.CorreoVerificado && estado.TelefonoVerificado)
        {
            context.Succeed(requirement);
        }
    }
}