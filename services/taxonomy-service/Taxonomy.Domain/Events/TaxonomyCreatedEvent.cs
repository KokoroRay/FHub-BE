namespace Taxonomy.Domain.Events;

// Sự kiện miền (Domain Event) phát sinh khi tạo mới một mục Taxonomy
public record TaxonomyCreatedEvent(Guid Id);
