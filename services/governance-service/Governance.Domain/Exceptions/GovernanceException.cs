using System;

namespace Governance.Domain.Exceptions;

// Lớp ngoại lệ cơ sở cho các lỗi nghiệp vụ trong Governance Service
public class GovernanceException : Exception
{
    public GovernanceException(string msg) : base(msg) {}
}
