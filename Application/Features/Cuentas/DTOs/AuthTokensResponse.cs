using System;

namespace Application.Features.Cuentas.DTOs;

public record AuthTokensResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiraEn,
    string RefreshToken,
    string TokenType = "Bearer"
);