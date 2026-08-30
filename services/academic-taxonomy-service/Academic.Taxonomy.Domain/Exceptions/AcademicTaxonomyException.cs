using System;

namespace Academic.Taxonomy.Domain.Exceptions;

public class AcademicTaxonomyException : Exception
{
    public AcademicTaxonomyException(string msg) : base(msg) {}
}
