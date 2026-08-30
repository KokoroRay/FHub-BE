using System;

namespace Identity.Domain.Exceptions;

public class InvalidCredentialException : Exception
{
    public InvalidCredentialException() : base("Invalid credentials provided.") {}
}
