using System;

namespace Application.Features.Cuentas.DTOs;

public record RestablecerContrasenaRequest(
    string Correo,
    string Token,
    string NuevaContrasena
);
