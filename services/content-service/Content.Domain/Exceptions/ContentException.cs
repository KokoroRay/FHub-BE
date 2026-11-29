using System;

namespace Content.Domain.Exceptions;

// Ngoại lệ nghiệp vụ chung của tầng Domain trong Content Service
public class ContentException : Exception
{
    public ContentException(string msg) : base(msg) {}
}
