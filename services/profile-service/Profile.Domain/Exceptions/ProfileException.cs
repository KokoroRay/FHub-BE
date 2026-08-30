using System;

namespace Profile.Domain.Exceptions;

public class ProfileException : Exception
{
    public ProfileException(string msg) : base(msg) {}
}
