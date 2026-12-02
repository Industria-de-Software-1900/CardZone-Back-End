using System;

namespace Core.Exceptions;

public class TooManyRequestsException : Exception
{
    public int SegundosRestantes { get; }

    public TooManyRequestsException(string message, int segundosRestantes) : base(message)
    {
        SegundosRestantes = segundosRestantes;
    }
}
