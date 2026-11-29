namespace Application.Features.Usuarios.DTOs;

public record  ActualizarPerfilRequest(
    string NombreUsuario,
    string Ciudad,
    string? Descripcion
);
