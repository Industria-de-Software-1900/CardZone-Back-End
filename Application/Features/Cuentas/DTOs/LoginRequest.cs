using System;

namespace Application.Features.Cuentas.DTOs;

public record LoginRequest(
    string UsuarioCorreo,
    string Contrasena,
    string? Dispositivo =null);
