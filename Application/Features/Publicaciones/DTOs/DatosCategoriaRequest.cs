namespace Application.Features.Publicaciones.DTOs;

/// <summary>Datos de la publicación que dependen de la categoría elegida.</summary>
public record DatosCategoriaRequest(
    short CategoriaId,
    string CondicionDeclarada,
    DetalleTcgRequest? DetalleTcg,
    DetalleVideojuegoRequest? DetalleVideojuego) : IDatosCategoriaPublicacion;
