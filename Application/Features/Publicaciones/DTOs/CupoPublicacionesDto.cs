using Core.Enums;

namespace Application.Features.Publicaciones.DTOs;

/// <summary>
/// Plan del usuario y publicaciones que ocupan cupo (HU-02.5).
/// </summary>
public record CupoPublicacionesDto(PlanUsuario Plan, int Activas);
