namespace Academic.Taxonomy.Domain.Exceptions;

public class MajorAlreadyExistsException : AcademicTaxonomyException
{
    public MajorAlreadyExistsException(string majorName, int campusId) 
        : base($"Major with name '{majorName}' already exists in Campus ID {campusId}.")
    {
    }
}
