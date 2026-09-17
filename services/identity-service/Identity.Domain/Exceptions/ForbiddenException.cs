using System;

namespace Identity.Domain.Exceptions;

public class ForbiddenException : Exception
{
    public ForbiddenException(string message = "Access is forbidden.") : base(message)
    {
    }
}
