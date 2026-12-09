using Core.Enums;
using Core.Exceptions;

namespace Core.Rules;

/// <summary>
/// HU-02.5: el plan Gratis admite como máximo 2 publicaciones activas; el plan Pro no tiene límite.
/// </summary>
public static class LimitePublicaciones
{
    public const int MaximoPlanGratis = 2;
    public const string CodigoError = "LIMITE_PLAN";

    /// <summary>
    /// Publicaciones activas que aún puede tener el usuario; null si su plan no tiene límite.
    /// </summary>
    public static int? Restantes(PlanUsuario plan, int activas)
    {
        return plan switch
        {
            PlanUsuario.Gratis => Math.Max(0, MaximoPlanGratis - activas),
            _ => null
        };
    }

    /// <summary>
    /// Lanza ReglaNegocioException si el usuario no puede sumar otra publicación activa.
    /// </summary>
    public static void ValidarNuevaActiva(PlanUsuario plan, int activas)
    {
        if (Restantes(plan, activas) is 0)
        {
            throw new ReglaNegocioException(
                CodigoError,
                $"El plan Gratis permite como máximo {MaximoPlanGratis} publicaciones activas. Pausa o finaliza una, o cámbiate a Pro.");
        }
    }
}
