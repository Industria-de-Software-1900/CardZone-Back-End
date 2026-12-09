namespace Application.Features.Publicaciones.DTOs;

public record DetalleTcgRequest(short JuegoId, string SetEdicion, string Idioma, string? NumeroCarta, bool Graduada = false);
