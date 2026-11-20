using System;

namespace Application.Features.Cuentas.DTOs;

public record RefreshTokenRequest(
    string AccesToken,
    DateTimeOffset AccessTokenExpiraEn,
    string RefreshToken,
    string TokenType ="Bearer"
    
);
