using Core.Exceptions;

namespace Core.Rules;

/// <summary>HU-07.3: con un bloqueo en cualquier dirección no se envían mensajes ni se abren conversaciones nuevas.</summary>
public static class BloqueoUsuarios
{
    public const string CodigoError = "USUARIO_BLOQUEADO";

    public static ReglaNegocioException Error() =>
        new(CodigoError, "No puede enviar mensajes a este usuario.");
}
