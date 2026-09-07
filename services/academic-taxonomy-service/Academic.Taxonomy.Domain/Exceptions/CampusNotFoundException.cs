namespace Academic.Taxonomy.Domain.Exceptions;

public class CampusNotFoundException : AcademicTaxonomyException
{
    public CampusNotFoundException(int campusId)
        : base($"Campus with ID {campusId} was not found.")
    {
    }
}
