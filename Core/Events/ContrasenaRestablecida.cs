namespace Core.Events;

/// <summary>Aviso de seguridad: la contraseña del usuario se restableció y sus sesiones se cerraron.</summary>
public record ContrasenaRestablecida(Guid UsuarioId, DateTimeOffset OcurridoEn) : IEventoDominio;
