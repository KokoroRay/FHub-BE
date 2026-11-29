namespace Content.Domain.Exceptions;

// Ngoại lệ nghiệp vụ cho các thao tác quản lý quy trình hướng dẫn (Workflow)
public sealed class WorkflowException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
