using System;

namespace Content.Domain.Exceptions;

public class ContentException : Exception
{
    public ContentException(string msg) : base(msg) {}
}
