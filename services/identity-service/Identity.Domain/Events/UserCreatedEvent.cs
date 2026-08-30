namespace Identity.Domain.Events;

public record UserCreatedEvent(Guid UserId, string Email);
