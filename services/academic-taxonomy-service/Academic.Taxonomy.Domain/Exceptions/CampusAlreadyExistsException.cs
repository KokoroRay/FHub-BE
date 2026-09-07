namespace Academic.Taxonomy.Domain.Exceptions;

public class CampusAlreadyExistsException : AcademicTaxonomyException
{
    public CampusAlreadyExistsException(string campusName)
        : base($"Campus with name '{campusName}' already exists.")
    {
    }
}
