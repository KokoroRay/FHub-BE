using System;

namespace Taxonomy.Domain.Exceptions;

public class TaxonomyException : Exception
{
    public TaxonomyException(string msg) : base(msg) {}
}
