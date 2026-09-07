namespace Academic.Taxonomy.Domain.Exceptions;

public class CampusInUseException : AcademicTaxonomyException
{
    public CampusInUseException(int campusId)
        : base($"Campus with ID {campusId} cannot be deleted because it is currently referenced by active majors.")
    {
    }
}
