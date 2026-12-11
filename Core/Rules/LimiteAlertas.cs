using Core.Exceptions;

namespace Core.Rules;

/// <summary>
/// HU-03.4: cada usuario puede tener como máximo 10 alertas de búsqueda (activas o no).
/// </summary>
public static class LimiteAlertas
{
    public const int Maximo = 10;
    public const string CodigoError = "LIMITE_ALERTAS";

    public static void ValidarNueva(int alertasActuales)
    {
        if (alertasActuales >= Maximo)
        {
            throw new ReglaNegocioException(
                CodigoError,
                $"Puedes tener como máximo {Maximo} alertas. Elimina una para crear otra.");
        }
    }
}
