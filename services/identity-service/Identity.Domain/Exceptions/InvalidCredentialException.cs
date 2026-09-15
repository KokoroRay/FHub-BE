using System;

namespace Identity.Domain.Exceptions;

public class InvalidCredentialException : Exception
{
    public InvalidCredentialException(string message = "Invalid email or password.") : base(message)
    {
    }
}
