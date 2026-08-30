using System;

namespace Governance.Domain.Exceptions;

public class GovernanceException : Exception
{
    public GovernanceException(string msg) : base(msg) {}
}
