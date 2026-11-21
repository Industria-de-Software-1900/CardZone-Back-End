using System;

namespace Core.Exceptions;

public class UnauthorizedException : DomainException
{
    public UnauthorizedException(
        string message = "Credenciales Invalidas"
        ) : base(message)
    {
    }
}
