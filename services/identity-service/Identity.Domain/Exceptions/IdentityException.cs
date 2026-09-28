using System;

namespace Identity.Domain.Exceptions;

public class IdentityException : Exception
{
    public IdentityException(string msg) : base(msg) {}
}
