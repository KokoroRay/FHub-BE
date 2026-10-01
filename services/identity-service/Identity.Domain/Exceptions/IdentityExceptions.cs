namespace Identity.Domain.Exceptions;

public class IdentityException : Exception
{
    public IdentityException(string message) : base(message) { }
    public IdentityException(string message, Exception innerException) : base(message, innerException) { }
}

public class NotFoundException : IdentityException
{
    public NotFoundException(string name, object key)
        : base($"Entity \"{name}\" ({key}) was not found.") { }

    public NotFoundException(string message) : base(message) { }
}

public class ConflictException : IdentityException
{
    public ConflictException(string message) : base(message) { }
}

public class UnauthorizedException : IdentityException
{
    public UnauthorizedException(string message) : base(message) { }
}

public class ForbiddenException : IdentityException
{
    public ForbiddenException(string message) : base(message) { }
}

public class AccountLockedException : ForbiddenException
{
    public DateTime? LockedUntil { get; }

    public AccountLockedException(DateTime? lockedUntil, string message = "Account is temporarily locked due to multiple failed login attempts.")
        : base(message)
    {
        LockedUntil = lockedUntil;
    }
}

public sealed class IdentityValidationException : IdentityException
{
    public IDictionary<string, string[]> Errors { get; }

    public IdentityValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }

    public IdentityValidationException(string field, string error)
        : base("One or more validation errors occurred.")
    {
        Errors = new Dictionary<string, string[]>
        {
            { field, new[] { error } }
        };
    }
}
