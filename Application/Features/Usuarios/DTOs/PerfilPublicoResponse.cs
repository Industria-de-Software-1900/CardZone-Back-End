using System;

namespace Application.Features.Usuarios.DTOs;

public record PerfilPublicoResponse(
    Guid Id,
    string NombreUsuario,
    string? FotoUrl,
    string Ciudad,
    string? Descripcion,
    string Plan,
    DateTimeOffset FechaRegistro,
    decimal? PromedioVendedor,
    decimal? PromedioComprador,
    int VentasCompletadas,
    bool CorreoVerificado,
    bool TelefonoVerificado,
    bool IdentidadVerificada,
    IReadOnlyList<AnuncioActivoResumenDto> AnunciosActivos
);
