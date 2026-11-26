using System;

namespace Application.Features.Cuentas.DTOs;

public record RestablecerContrsenaRequest(
    string Correo,
    string Token,
    string NuevaContrasena
);
