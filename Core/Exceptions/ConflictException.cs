using System;
using System.Security.Cryptography.X509Certificates;

namespace Core.Exceptions;

public class ConflictException : DomainException
{
    public string Campo {get;}
    
    public ConflictException (string campo, string message) : base(message)
    {
        Campo = campo;
    }
}
