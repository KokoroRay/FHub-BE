namespace Governance.Domain.Events;

// Sự kiện miền phát sinh khi một bản ghi quản trị mới được tạo
public record GovernanceCreatedEvent(Guid Id);
