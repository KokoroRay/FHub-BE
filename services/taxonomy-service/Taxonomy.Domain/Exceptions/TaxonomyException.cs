using System;

namespace Taxonomy.Domain.Exceptions;

// Ngoại lệ nghiệp vụ chung của dịch vụ Taxonomy
public class TaxonomyException : Exception
{
    public TaxonomyException(string msg) : base(msg) {}
}
