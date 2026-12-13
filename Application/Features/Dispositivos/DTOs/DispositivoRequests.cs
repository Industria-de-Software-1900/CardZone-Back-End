namespace Application.Features.Dispositivos.DTOs;

/// <summary>Cuerpo de POST /dispositivos: token de FCM del teléfono y su plataforma (Android o iOS).</summary>
public record RegistrarDispositivoRequest(string Token, string Plataforma);

/// <summary>Cuerpo de DELETE /dispositivos: el token que se quita (por ejemplo, al cerrar sesión).</summary>
public record QuitarDispositivoRequest(string Token);
