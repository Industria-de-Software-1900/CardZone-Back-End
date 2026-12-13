using Core.Exceptions;

namespace Core.Rules;

/// <summary>HU-03.4: un usuario puede tener como máximo 10 alertas de búsqueda activas.</summary>
public static class LimiteAlertas
{
    public const int MaximoActivas = 10;
    public const string CodigoError = "LIMITE_ALERTAS";

    /// <summary>Lanza ReglaNegocioException (422) si el usuario ya tiene el máximo de alertas activas.</summary>
    public static void ValidarNuevaActiva(int activas)
    {
        if (activas >= MaximoActivas)
            throw new ReglaNegocioException(
                CodigoError,
                $"Puedes tener como máximo {MaximoActivas} alertas activas. Pausa o borra una para crear otra.");
    }
}
