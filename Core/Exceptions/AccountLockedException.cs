using System;

namespace Core.Exceptions;

public class AccountLockedException : DomainException
{
    public int SegundosRestantes {get;}

    public AccountLockedException(int segundosRestantes) 
        : base("Conta bloqueada temporalmente por demasiados intentos fallidos")
    {
        SegundosRestantes = segundosRestantes;
    }
}
