using Application.Features.Notificaciones.DTOs;
using Core.Constants;
using Core.Rules;

namespace Application.Features.Notificaciones.Services;

/// <summary>Catálogo + filas guardadas → una preferencia por tipo visible, con sus tres canales.</summary>
public static class MapeoPreferencias
{
    public static IReadOnlyList<PreferenciaNotificacionDto> AResponse(IReadOnlyCollection<PreferenciaGuardada> guardadas)
    {
        var desactivadas = guardadas
            .Where(p => !p.Activa)
            .Select(p => (p.Tipo, p.Canal))
            .ToHashSet();

        bool Activa(CatalogoNotificaciones.TipoNotificacion tipo, string canal) =>
            tipo.Obligatoria || !desactivadas.Contains((tipo.Tipo, canal));

        return CatalogoNotificaciones.Tipos
            .Where(t => t.EnPreferencias)
            .Select(t => new PreferenciaNotificacionDto(
                t.Tipo,
                t.Descripcion,
                t.Obligatoria,
                Activa(t, CanalesNotificacion.App),
                Activa(t, CanalesNotificacion.Correo),
                Activa(t, CanalesNotificacion.Push)))
            .ToList();
    }
}
