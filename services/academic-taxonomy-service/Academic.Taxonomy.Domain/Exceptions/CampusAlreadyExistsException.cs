namespace Academic.Taxonomy.Domain.Exceptions;

/// <summary>
/// Ngoại lệ được ném khi cố tạo hoặc cập nhật Campus với CampusCode hoặc CampusName đã tồn tại trong hệ thống.
/// Ánh xạ tới HTTP 409 Conflict trong GlobalExceptionMiddleware.
/// </summary>
public class CampusAlreadyExistsException : AcademicTaxonomyException
{
    /// <summary>
    /// Tạo ngoại lệ với thông báo chi tiết hơn để phân biệt loại xung đột.
    /// </summary>
    /// <param name="fieldName">Tên field bị trùng (ví dụ: "code", "name").</param>
    /// <param name="value">Giá trị bị trùng.</param>
    public CampusAlreadyExistsException(string fieldName, string value)
        : base($"A campus with the {fieldName} '{value}' already exists.")
    {
        FieldName = fieldName;
        Value = value;
    }

    /// <summary>Tên field bị trùng ("code" hoặc "name").</summary>
    public string FieldName { get; }

    /// <summary>Giá trị bị trùng.</summary>
    public string Value { get; }
}
