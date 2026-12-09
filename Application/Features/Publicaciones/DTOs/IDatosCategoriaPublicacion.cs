namespace Application.Features.Publicaciones.DTOs;

/// <summary>Datos de la publicación que dependen de la categoría elegida.</summary>
public interface IDatosCategoriaPublicacion
{
    short CategoriaId { get; }
    string CondicionDeclarada { get; }
    DetalleTcgRequest? DetalleTcg { get; }
    DetalleVideojuegoRequest? DetalleVideojuego { get; }
}
