namespace Academic.Taxonomy.Domain.Exceptions;

public class MajorNotFoundException : AcademicTaxonomyException
{
    public MajorNotFoundException(int majorId) 
        : base($"Major with ID {majorId} was not found.")
    {
    }
}
