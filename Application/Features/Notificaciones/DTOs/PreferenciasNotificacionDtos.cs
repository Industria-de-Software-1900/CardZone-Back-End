namespace Application.Features.Notificaciones.DTOs;

/// <summary>Un tipo de aviso con sus tres canales. Obligatoria: pagos y seguridad, no se puede desactivar.</summary>
public record PreferenciaNotificacionDto(
    string Tipo,
    string Descripcion,
    bool Obligatoria,
    bool App,
    bool Correo,
    bool Push);

public record ActualizarPreferenciasRequest(IReadOnlyList<PreferenciaCanalesRequest>? Preferencias);

public record PreferenciaCanalesRequest(string Tipo, bool App, bool Correo, bool Push);

/// <summary>Fila guardada de preferencia_notificacion.</summary>
public record PreferenciaGuardada(string Tipo, string Canal, bool Activa);
