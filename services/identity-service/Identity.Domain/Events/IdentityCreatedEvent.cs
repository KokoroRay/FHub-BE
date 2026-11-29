namespace Identity.Domain.Events;

// Domain event phát ra khi một đối tượng định danh mới được tạo
public record IdentityCreatedEvent(Guid Id);
