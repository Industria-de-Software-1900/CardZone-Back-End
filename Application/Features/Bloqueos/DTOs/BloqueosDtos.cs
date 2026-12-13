namespace Application.Features.Bloqueos.DTOs;

public record BloquearUsuarioRequest(Guid UsuarioId);

/// <summary>Persona que el usuario autenticado bloqueó.</summary>
public record UsuarioBloqueadoDto(Guid UsuarioId, string NombreUsuario, DateTimeOffset BloqueadoEn);
