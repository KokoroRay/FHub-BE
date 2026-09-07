namespace Academic.Taxonomy.Domain.Exceptions;

public class MajorInUseException : AcademicTaxonomyException
{
    public MajorInUseException(int majorId) 
        : base($"Major with ID {majorId} cannot be deleted because it is currently in use.")
    {
    }
}
