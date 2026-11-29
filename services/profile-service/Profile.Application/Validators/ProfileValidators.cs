using FluentValidation;
using Profile.Application.Features.Commands;

namespace Profile.Application.Validators;

// Validator kiểm tra dữ liệu đầu vào khi cập nhật thông tin cá nhân và danh sách liên kết
public sealed class UpdatePersonalInfoValidator : AbstractValidator<UpdatePersonalInfoCommand>
{
    // Danh sách tên nền tảng mạng xã hội được hỗ trợ
    private static readonly HashSet<string> _allowedPlatforms = new(StringComparer.OrdinalIgnoreCase)
    {
        "GitHub", "LinkedIn", "Facebook", "Twitter", "Instagram", "YouTube", "Website", "Other"
    };

    public UpdatePersonalInfoValidator()
    {
        // Kiểm tra độ dài tên hiển thị, bio và tính hợp lệ của AvatarUrl
        RuleFor(x => x.DisplayName)
            .MaximumLength(100).WithMessage("DisplayName must not exceed 100 characters.")
            .When(x => x.DisplayName is not null);

        RuleFor(x => x.Bio)
            .MaximumLength(1000).WithMessage("Bio must not exceed 1000 characters.")
            .When(x => x.Bio is not null);

        RuleFor(x => x.AvatarUrl)
            .MaximumLength(1000).WithMessage("AvatarUrl must not exceed 1000 characters.")
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out _))
            .WithMessage("AvatarUrl must be a valid absolute URL.")
            .When(x => !string.IsNullOrEmpty(x.AvatarUrl));

        // Giới hạn tối đa 10 liên kết mạng xã hội cho mỗi hồ sơ
        RuleFor(x => x.Links)
            .NotNull().WithMessage("Links list must not be null.")
            .Must(links => links.Count <= 10).WithMessage("Cannot have more than 10 profile links.");

        // Kiểm tra từng phần tử liên kết (tên nền tảng, URL tuyệt đối, thứ tự hiển thị)
        RuleForEach(x => x.Links).ChildRules(link =>
        {
            link.RuleFor(l => l.PlatformName)
                .NotEmpty().WithMessage("PlatformName is required.")
                .MaximumLength(50).WithMessage("PlatformName must not exceed 50 characters.");

            link.RuleFor(l => l.Url)
                .NotEmpty().WithMessage("Link URL is required.")
                .MaximumLength(1000).WithMessage("Link URL must not exceed 1000 characters.")
                .Must(url => Uri.TryCreate(url, UriKind.Absolute, out _))
                .WithMessage("Link URL must be a valid absolute URL.");

            link.RuleFor(l => l.DisplayOrder)
                .GreaterThanOrEqualTo(0).WithMessage("DisplayOrder must be >= 0.");
        });
    }
}

// Validator kiểm tra thông tin học thuật (ID dương, học kỳ 1-12, năm tốt nghiệp hợp lệ)
public sealed class UpdateAcademicInfoValidator : AbstractValidator<UpdateAcademicInfoCommand>
{
    private static readonly short CurrentYear = (short)DateTime.UtcNow.Year;

    public UpdateAcademicInfoValidator()
    {
        RuleFor(x => x.CampusId)
            .GreaterThan(0).WithMessage("CampusId must be a positive number.")
            .When(x => x.CampusId.HasValue);

        RuleFor(x => x.MajorId)
            .GreaterThan(0).WithMessage("MajorId must be a positive number.")
            .When(x => x.MajorId.HasValue);

        RuleFor(x => x.SpecializationId)
            .GreaterThan(0).WithMessage("SpecializationId must be a positive number.")
            .When(x => x.SpecializationId.HasValue);

        RuleFor(x => x.CurrentSemester)
            .InclusiveBetween((short)1, (short)12)
            .WithMessage("CurrentSemester must be between 1 and 12.")
            .When(x => x.CurrentSemester.HasValue);

        RuleFor(x => x.GraduationYear)
            .InclusiveBetween((short)2000, (short)(CurrentYear + 10))
            .WithMessage($"GraduationYear must be between 2000 and {CurrentYear + 10}.")
            .When(x => x.GraduationYear.HasValue);
    }
}

// Validator kiểm tra chuỗi cấu hình feed (không rỗng, <= 10.000 ký tự và phải là JSON hợp lệ)
public sealed class UpdateFeedPreferencesValidator : AbstractValidator<UpdateFeedPreferencesCommand>
{
    public UpdateFeedPreferencesValidator()
    {
        RuleFor(x => x.FeedPreferenceJson)
            .NotEmpty().WithMessage("FeedPreferenceJson must not be empty.")
            .MaximumLength(10000).WithMessage("FeedPreferenceJson must not exceed 10,000 characters.")
            .Must(BeValidJson).WithMessage("FeedPreferenceJson must be valid JSON.");
    }

    // Thử parse chuỗi bằng JsonDocument để xác nhận cú pháp JSON hợp lệ
    private static bool BeValidJson(string json)
    {
        try
        {
            System.Text.Json.JsonDocument.Parse(json);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

// Validator kiểm tra cài đặt quyền riêng tư (ProfileVisibility thuộc tập giá trị cho phép)
public sealed class UpdatePrivacySettingsValidator : AbstractValidator<UpdatePrivacySettingsCommand>
{
    private static readonly string[] _allowedVisibilities = ["PUBLIC", "CONNECTIONS_ONLY", "PRIVATE"];

    public UpdatePrivacySettingsValidator()
    {
        RuleFor(x => x.ProfileVisibility)
            .NotEmpty().WithMessage("ProfileVisibility is required.")
            .Must(v => _allowedVisibilities.Contains(v?.ToUpperInvariant()))
            .WithMessage($"ProfileVisibility must be one of: {string.Join(", ", _allowedVisibilities)}.");
    }
}

// Validator kiểm tra đầu vào khi thêm tag bị chặn (UserId và SemanticTagId phải > 0)
public sealed class AddMutedTagValidator : AbstractValidator<AddMutedTagCommand>
{
    public AddMutedTagValidator()
    {
        RuleFor(x => x.SemanticTagId)
            .GreaterThan(0).WithMessage("SemanticTagId must be a positive number.");

        RuleFor(x => x.UserId)
            .GreaterThan(0).WithMessage("UserId must be a positive number.");
    }
}

// Validator kiểm tra định dạng xuất dữ liệu cá nhân (chỉ hỗ trợ JSON hoặc CSV)
public sealed class CreateDataExportRequestValidator : AbstractValidator<CreateDataExportRequestCommand>
{
    private static readonly string[] _allowedFormats = ["JSON", "CSV"];

    public CreateDataExportRequestValidator()
    {
        RuleFor(x => x.ExportFormat)
            .NotEmpty().WithMessage("ExportFormat is required.")
            .Must(f => _allowedFormats.Contains(f?.ToUpperInvariant()))
            .WithMessage($"ExportFormat must be one of: {string.Join(", ", _allowedFormats)}.");
    }
}
