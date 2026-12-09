namespace Core.Exceptions;

/// <summary>
/// Regla de negocio incumplida con un código estable para el cliente (se traduce a 422).
/// </summary>
public class ReglaNegocioException : DomainException
{
    public string Codigo { get; }

    public ReglaNegocioException(string codigo, string message) : base(message)
    {
        Codigo = codigo;
    }
}
