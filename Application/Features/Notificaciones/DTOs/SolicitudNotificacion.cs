namespace Application.Features.Notificaciones.DTOs;

/// <summary>Lo que se quiere avisar; NotificacionService decide los canales según el tipo y las preferencias.</summary>
public record SolicitudNotificacion(Guid UsuarioId, string Tipo, string Titulo, string Texto, string? Enlace);

/// <summary>Datos de contacto para los canales externos; Correo null si el usuario no tiene correo.</summary>
public record DestinatarioNotificacion(string NombreUsuario, string? Correo);
