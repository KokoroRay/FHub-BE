using Content.Application.DTOs.StudyMaterials;
using Content.Application.Features.Commands.StudyMaterials;
using Content.Application.Features.Queries.StudyMaterials;
using FluentValidation;

namespace Content.Application.Validators.StudyMaterials;

// Bộ kiểm tra hợp lệ cho payload tải lên tài liệu học tập dạng tệp.
public sealed class UploadMaterialFileRequestValidator : AbstractValidator<UploadMaterialFileRequest>
{
    public UploadMaterialFileRequestValidator()
    {
        When(x => x.CourseId.HasValue, () =>
        {
            RuleFor(x => x.CourseId!.Value)
                .GreaterThan(0)
                .WithMessage("CourseId must be a positive integer.");
        });

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .Must(t => t == t.Trim()).WithMessage("Title must not have leading or trailing whitespace.")
            .Must(t => !System.Text.RegularExpressions.Regex.IsMatch(t, @"\s{2,}"))
            .WithMessage("Title must not contain multiple consecutive whitespace characters.")
            .Length(3, 300).WithMessage("Title must be between 3 and 300 characters.")
            .Must(t => StudyMaterialTextRules.NotContainControlCharacters(t, false))
            .WithMessage("Title must not contain control characters.")
            .Must(t => StudyMaterialTextRules.NotContainInvisibleOrInvalidCharacters(t))
            .WithMessage("Title must not contain invisible or invalid characters.")
            .Must(StudyMaterialTextRules.ContainsOnlyAllowedPlainTextCharacters)
            .WithMessage($"Title contains invalid characters. Allowed characters: {StudyMaterialTextRules.AllowedPlainTextCharactersDescription}.")
            .Must(StudyMaterialTextRules.NotContainHtmlOrScript)
            .WithMessage("Title must not contain HTML tags or script injection.")
            .Must(StudyMaterialTextRules.NotContainDangerousSqlKeywords)
            .WithMessage("Title must not contain dangerous SQL keywords.")
            .Must(StudyMaterialTextRules.HasMeaningfulContent)
            .WithMessage("Title must contain at least one alphanumeric character.");

        When(x => !string.IsNullOrEmpty(x.Description), () =>
        {
            RuleFor(x => x.Description!)
                .Must(d => !string.IsNullOrWhiteSpace(d)).WithMessage("Description must not be only whitespace.")
                .Length(1, 1000).WithMessage("Description must not exceed 1000 characters.")
                .Must(d => StudyMaterialTextRules.NotContainControlCharacters(d, true))
                .WithMessage("Description must not contain invalid control characters.")
                .Must(d => StudyMaterialTextRules.NotContainInvisibleOrInvalidCharacters(d))
                .WithMessage("Description must not contain invisible characters.")
                .Must(StudyMaterialTextRules.NotContainHtmlOrScript)
                .WithMessage("Description must not contain HTML tags or script injection.")
                .Must(StudyMaterialTextRules.NotContainDangerousSqlKeywords)
                .WithMessage("Description must not contain dangerous SQL keywords.");
        });

        When(x => x.SemanticTagIds != null, () =>
        {
            RuleFor(x => x.SemanticTagIds!)
                .Must(ids => ids.Length <= 10).WithMessage("A maximum of 10 semantic tags is allowed.")
                .Must(ids => ids.All(id => id > 0)).WithMessage("All semantic tag IDs must be positive integers.")
                .Must(ids => ids.Distinct().Count() == ids.Length).WithMessage("Semantic tag IDs must be distinct.");
        });
    }
}

// Bộ kiểm tra hợp lệ cho lệnh tải lên một tệp tài liệu học tập.
public sealed class UploadStudyMaterialFileCommandValidator : AbstractValidator<UploadStudyMaterialFileCommand>
{
    public UploadStudyMaterialFileCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull().WithMessage("Request payload is required.")
            .SetValidator(new UploadMaterialFileRequestValidator());

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("FileName is required.")
            .MaximumLength(255).WithMessage("FileName must not exceed 255 characters.")
            .Must(StudyMaterialTextRules.IsAllowedExtension)
            .WithMessage("File extension is not allowed. Supported formats: .pdf, .docx, .doc, .pptx, .ppt, .xlsx, .xls, .txt, .zip, .rar, .7z, .cs, .java, .py, .cpp, .c, .sql, .json, .md.");

        RuleFor(x => x.FileSizeBytes)
            .GreaterThan(0).WithMessage("File cannot be empty.")
            .LessThanOrEqualTo(StudyMaterialTextRules.MaxFileSizeBytes)
            .WithMessage("File size exceeds maximum allowed limit of 50 MB.");

        RuleFor(x => x.FileStream)
            .NotNull().WithMessage("File stream cannot be null.");
    }
}

// Bộ kiểm tra hợp lệ cho từng tệp tin trong danh sách tải lên nhiều tệp.
public sealed class UploadMaterialFileItemValidator : AbstractValidator<UploadMaterialFileItem>
{
    public UploadMaterialFileItemValidator()
    {
        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("FileName is required.")
            .MaximumLength(255).WithMessage("FileName must not exceed 255 characters.")
            .Must(StudyMaterialTextRules.IsAllowedExtension)
            .WithMessage("File extension is not allowed. Supported formats: .pdf, .docx, .doc, .pptx, .ppt, .xlsx, .xls, .txt, .zip, .rar, .7z, .cs, .java, .py, .cpp, .c, .sql, .json, .md.");

        RuleFor(x => x.FileSizeBytes)
            .GreaterThan(0).WithMessage("File cannot be empty.")
            .LessThanOrEqualTo(StudyMaterialTextRules.MaxFileSizeBytes)
            .WithMessage("File size exceeds maximum allowed limit of 50 MB.");

        RuleFor(x => x.FileStream)
            .NotNull().WithMessage("File stream cannot be null.");
    }
}

// Bộ kiểm tra hợp lệ cho lệnh tải lên nhiều tệp tài liệu học tập.
public sealed class UploadStudyMaterialFilesCommandValidator : AbstractValidator<UploadStudyMaterialFilesCommand>
{
    public UploadStudyMaterialFilesCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull().WithMessage("Request payload is required.")
            .SetValidator(new UploadMaterialFileRequestValidator());

        RuleFor(x => x.Files)
            .NotNull().WithMessage("At least one file must be uploaded.")
            .Must(files => files.Count > 0).WithMessage("At least one file must be uploaded.")
            .Must(files => files.Count <= StudyMaterialTextRules.MaxFilesPerUpload)
            .WithMessage($"A maximum of {StudyMaterialTextRules.MaxFilesPerUpload} files can be uploaded at once.")
            .Must(files => files.Sum(f => f.FileSizeBytes) <= StudyMaterialTextRules.MaxTotalUploadSizeBytes)
            .WithMessage("Total upload size exceeds maximum allowed limit of 200 MB.");

        RuleForEach(x => x.Files)
            .SetValidator(new UploadMaterialFileItemValidator());
    }
}

// Bộ kiểm tra hợp lệ cho payload thêm tài liệu học tập dạng liên kết ngoài.
public sealed class AddMaterialLinkRequestValidator : AbstractValidator<AddMaterialLinkRequest>
{
    public AddMaterialLinkRequestValidator()
    {
        When(x => x.CourseId.HasValue, () =>
        {
            RuleFor(x => x.CourseId!.Value)
                .GreaterThan(0).WithMessage("CourseId must be a positive integer.");
        });

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .Must(t => t == t.Trim()).WithMessage("Title must not have leading or trailing whitespace.")
            .Must(t => !System.Text.RegularExpressions.Regex.IsMatch(t, @"\s{2,}"))
            .WithMessage("Title must not contain multiple consecutive whitespace characters.")
            .Length(3, 300).WithMessage("Title must be between 3 and 300 characters.")
            .Must(t => StudyMaterialTextRules.NotContainControlCharacters(t, false))
            .WithMessage("Title must not contain control characters.")
            .Must(t => StudyMaterialTextRules.NotContainInvisibleOrInvalidCharacters(t))
            .WithMessage("Title must not contain invisible or invalid characters.")
            .Must(StudyMaterialTextRules.ContainsOnlyAllowedPlainTextCharacters)
            .WithMessage($"Title contains invalid characters. Allowed characters: {StudyMaterialTextRules.AllowedPlainTextCharactersDescription}.")
            .Must(StudyMaterialTextRules.NotContainHtmlOrScript)
            .WithMessage("Title must not contain HTML tags or script injection.")
            .Must(StudyMaterialTextRules.NotContainDangerousSqlKeywords)
            .WithMessage("Title must not contain dangerous SQL keywords.")
            .Must(StudyMaterialTextRules.HasMeaningfulContent)
            .WithMessage("Title must contain at least one alphanumeric character.");

        RuleFor(x => x.ExternalUrl)
            .NotEmpty().WithMessage("ExternalUrl is required.")
            .Length(10, 1000).WithMessage("ExternalUrl must be between 10 and 1000 characters.")
            .Must(StudyMaterialTextRules.BeValidHttpUrl)
            .WithMessage("ExternalUrl must be a valid absolute HTTP or HTTPS URL, and must not target internal or loopback addresses.")
            .Must(StudyMaterialTextRules.NotContainHtmlOrScript)
            .WithMessage("ExternalUrl must not contain HTML tags or script injection.")
            .Must(StudyMaterialTextRules.NotContainDangerousSqlKeywords)
            .WithMessage("ExternalUrl must not contain dangerous SQL keywords.");

        When(x => !string.IsNullOrEmpty(x.Description), () =>
        {
            RuleFor(x => x.Description!)
                .Must(d => !string.IsNullOrWhiteSpace(d)).WithMessage("Description must not be only whitespace.")
                .Length(1, 1000).WithMessage("Description must not exceed 1000 characters.")
                .Must(d => StudyMaterialTextRules.NotContainControlCharacters(d, true))
                .WithMessage("Description must not contain invalid control characters.")
                .Must(d => StudyMaterialTextRules.NotContainInvisibleOrInvalidCharacters(d))
                .WithMessage("Description must not contain invisible characters.")
                .Must(StudyMaterialTextRules.NotContainHtmlOrScript)
                .WithMessage("Description must not contain HTML tags or script injection.")
                .Must(StudyMaterialTextRules.NotContainDangerousSqlKeywords)
                .WithMessage("Description must not contain dangerous SQL keywords.");
        });

        When(x => x.SemanticTagIds != null, () =>
        {
            RuleFor(x => x.SemanticTagIds!)
                .Must(ids => ids.Length <= 10).WithMessage("A maximum of 10 semantic tags is allowed.")
                .Must(ids => ids.All(id => id > 0)).WithMessage("All semantic tag IDs must be positive integers.")
                .Must(ids => ids.Distinct().Count() == ids.Length).WithMessage("Semantic tag IDs must be distinct.");
        });
    }
}

// Bộ kiểm tra hợp lệ cho lệnh thêm tài liệu học tập dạng liên kết ngoài.
public sealed class AddStudyMaterialLinkCommandValidator : AbstractValidator<AddStudyMaterialLinkCommand>
{
    public AddStudyMaterialLinkCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull().WithMessage("Request payload is required.")
            .SetValidator(new AddMaterialLinkRequestValidator());
    }
}

// Bộ kiểm tra hợp lệ cho payload cập nhật siêu dữ liệu tài liệu học tập.
public sealed class UpdateMaterialMetadataRequestValidator : AbstractValidator<UpdateMaterialMetadataRequest>
{
    public UpdateMaterialMetadataRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .Must(t => t == t.Trim()).WithMessage("Title must not have leading or trailing whitespace.")
            .Must(t => !System.Text.RegularExpressions.Regex.IsMatch(t, @"\s{2,}"))
            .WithMessage("Title must not contain multiple consecutive whitespace characters.")
            .Length(3, 300).WithMessage("Title must be between 3 and 300 characters.")
            .Must(t => StudyMaterialTextRules.NotContainControlCharacters(t, false))
            .WithMessage("Title must not contain control characters.")
            .Must(t => StudyMaterialTextRules.NotContainInvisibleOrInvalidCharacters(t))
            .WithMessage("Title must not contain invisible or invalid characters.")
            .Must(StudyMaterialTextRules.ContainsOnlyAllowedPlainTextCharacters)
            .WithMessage($"Title contains invalid characters. Allowed characters: {StudyMaterialTextRules.AllowedPlainTextCharactersDescription}.")
            .Must(StudyMaterialTextRules.NotContainHtmlOrScript)
            .WithMessage("Title must not contain HTML tags or script injection.")
            .Must(StudyMaterialTextRules.NotContainDangerousSqlKeywords)
            .WithMessage("Title must not contain dangerous SQL keywords.")
            .Must(StudyMaterialTextRules.HasMeaningfulContent)
            .WithMessage("Title must contain at least one alphanumeric character.");

        When(x => !string.IsNullOrEmpty(x.Description), () =>
        {
            RuleFor(x => x.Description!)
                .Must(d => !string.IsNullOrWhiteSpace(d)).WithMessage("Description must not be only whitespace.")
                .Length(1, 1000).WithMessage("Description must not exceed 1000 characters.")
                .Must(d => StudyMaterialTextRules.NotContainControlCharacters(d, true))
                .WithMessage("Description must not contain invalid control characters.")
                .Must(d => StudyMaterialTextRules.NotContainInvisibleOrInvalidCharacters(d))
                .WithMessage("Description must not contain invisible characters.")
                .Must(StudyMaterialTextRules.NotContainHtmlOrScript)
                .WithMessage("Description must not contain HTML tags or script injection.")
                .Must(StudyMaterialTextRules.NotContainDangerousSqlKeywords)
                .WithMessage("Description must not contain dangerous SQL keywords.");
        });

        When(x => !string.IsNullOrEmpty(x.ExternalUrl), () =>
        {
            RuleFor(x => x.ExternalUrl!)
                .Length(10, 1000).WithMessage("ExternalUrl must be between 10 and 1000 characters.")
                .Must(StudyMaterialTextRules.BeValidHttpUrl)
                .WithMessage("ExternalUrl must be a valid absolute HTTP or HTTPS URL, and must not target internal or loopback addresses.")
                .Must(StudyMaterialTextRules.NotContainHtmlOrScript)
                .WithMessage("ExternalUrl must not contain HTML tags or script injection.")
                .Must(StudyMaterialTextRules.NotContainDangerousSqlKeywords)
                .WithMessage("ExternalUrl must not contain dangerous SQL keywords.");
        });

        When(x => x.SemanticTagIds != null, () =>
        {
            RuleFor(x => x.SemanticTagIds!)
                .Must(ids => ids.Length <= 10).WithMessage("A maximum of 10 semantic tags is allowed.")
                .Must(ids => ids.All(id => id > 0)).WithMessage("All semantic tag IDs must be positive integers.")
                .Must(ids => ids.Distinct().Count() == ids.Length).WithMessage("Semantic tag IDs must be distinct.");
        });

        When(x => x.CourseId.HasValue, () =>
        {
            RuleFor(x => x.CourseId!.Value)
                .GreaterThan(0).WithMessage("CourseId must be a positive integer.");
        });
    }
}

// Bộ kiểm tra hợp lệ cho lệnh cập nhật siêu dữ liệu tài liệu học tập.
public sealed class UpdateStudyMaterialMetadataCommandValidator : AbstractValidator<UpdateStudyMaterialMetadataCommand>
{
    public UpdateStudyMaterialMetadataCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.StudyMaterialId)
            .GreaterThan(0).WithMessage("StudyMaterialId must be a positive integer.");

        RuleFor(x => x.Request)
            .NotNull().WithMessage("Request payload is required.")
            .SetValidator(new UpdateMaterialMetadataRequestValidator());
    }
}

// Bộ kiểm tra hợp lệ cho lệnh xóa mềm tài liệu học tập.
public sealed class DeleteStudyMaterialCommandValidator : AbstractValidator<DeleteStudyMaterialCommand>
{
    public DeleteStudyMaterialCommandValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.StudyMaterialId)
            .GreaterThan(0).WithMessage("StudyMaterialId must be a positive integer.");
    }
}

// Bộ kiểm tra hợp lệ cho truy vấn danh sách tài liệu học tập.
public sealed class GetStudyMaterialsListQueryValidator : AbstractValidator<GetStudyMaterialsListQuery>
{
    private static readonly HashSet<string> AllowedSortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "createdat_desc", "createdat_asc", "title_asc", "title_desc", "downloads_desc"
    };

    public GetStudyMaterialsListQueryValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("PageNumber must be greater than or equal to 1.")
            .LessThanOrEqualTo(10000).WithMessage("PageNumber must not exceed 10000.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");

        When(x => x.CourseId.HasValue, () =>
        {
            RuleFor(x => x.CourseId!.Value)
                .GreaterThan(0).WithMessage("CourseId must be a positive integer.");
        });

        When(x => x.SemanticTagId.HasValue, () =>
        {
            RuleFor(x => x.SemanticTagId!.Value)
                .GreaterThan(0).WithMessage("SemanticTagId must be a positive integer.");
        });

        When(x => !string.IsNullOrEmpty(x.MaterialType), () =>
        {
            RuleFor(x => x.MaterialType!)
                .Must(t => t.Equals("FILE", StringComparison.OrdinalIgnoreCase) || t.Equals("LINK", StringComparison.OrdinalIgnoreCase))
                .WithMessage("MaterialType must be either 'FILE' or 'LINK'.");
        });

        When(x => !string.IsNullOrEmpty(x.Search), () =>
        {
            RuleFor(x => x.Search!)
                .MaximumLength(100).WithMessage("Search keyword must not exceed 100 characters.")
                .Must(StudyMaterialTextRules.NotContainHtmlOrScript)
                .WithMessage("Search keyword must not contain HTML tags or script injection.")
                .Must(StudyMaterialTextRules.NotContainDangerousSqlKeywords)
                .WithMessage("Search keyword must not contain dangerous SQL keywords.");
        });

        When(x => !string.IsNullOrEmpty(x.SortBy), () =>
        {
            RuleFor(x => x.SortBy!)
                .Must(AllowedSortFields.Contains)
                .WithMessage("SortBy must be one of: createdAt_desc, createdAt_asc, title_asc, title_desc, downloads_desc.");
        });
    }
}

// Bộ kiểm tra hợp lệ cho truy vấn chi tiết tài liệu học tập.
public sealed class GetStudyMaterialDetailQueryValidator : AbstractValidator<GetStudyMaterialDetailQuery>
{
    public GetStudyMaterialDetailQueryValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.StudyMaterialId)
            .GreaterThan(0).WithMessage("StudyMaterialId must be a positive integer.");
    }
}

// Bộ kiểm tra hợp lệ cho truy vấn tải xuống tệp tài liệu học tập.
public sealed class DownloadStudyMaterialQueryValidator : AbstractValidator<DownloadStudyMaterialQuery>
{
    public DownloadStudyMaterialQueryValidator()
    {
        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive integer.");

        RuleFor(x => x.StudyMaterialId)
            .GreaterThan(0).WithMessage("StudyMaterialId must be a positive integer.");

        When(x => x.FileId.HasValue, () =>
        {
            RuleFor(x => x.FileId!.Value)
                .GreaterThan(0).WithMessage("FileId must be a positive integer.");
        });
    }
}

