namespace Core.Exceptions;

/// <summary>
/// El usuario está autenticado pero no puede operar sobre el recurso (se traduce a 403).
/// </summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}
