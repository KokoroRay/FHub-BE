namespace Academic.Taxonomy.Domain.Entities;

public class AcademicTaxonomy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
