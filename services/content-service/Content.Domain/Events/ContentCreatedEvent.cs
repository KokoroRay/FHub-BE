namespace Content.Domain.Events;

// Sự kiện domain phát sinh khi một nội dung mới được tạo
public record ContentCreatedEvent(Guid Id);
