using Content.Application.DTOs.StudyMaterials;
using MediatR;

namespace Content.Application.Features.Commands.StudyMaterials;

// Lệnh tải lên tài liệu học tập gồm một tệp tin duy nhất.
public sealed record UploadStudyMaterialFileCommand(
    long UserId,
    UploadMaterialFileRequest Request,
    Stream FileStream,
    string FileName,
    string ContentType,
    long FileSizeBytes) : IRequest<StudyMaterialDto>;

// Lệnh tải lên tài liệu học tập gồm nhiều tệp tin đính kèm.
public sealed record UploadStudyMaterialFilesCommand(
    long UserId,
    UploadMaterialFileRequest Request,
    IReadOnlyList<UploadMaterialFileItem> Files) : IRequest<StudyMaterialDto>;

// Lệnh thêm tài liệu học tập dạng liên kết ngoài (external URL).
public sealed record AddStudyMaterialLinkCommand(
    long UserId,
    AddMaterialLinkRequest Request) : IRequest<StudyMaterialDto>;

// Lệnh cập nhật siêu dữ liệu của tài liệu học tập.
public sealed record UpdateStudyMaterialMetadataCommand(
    long UserId,
    long StudyMaterialId,
    UpdateMaterialMetadataRequest Request) : IRequest<StudyMaterialDto>;

// Lệnh xóa mềm tài liệu học tập.
public sealed record DeleteStudyMaterialCommand(
    long UserId,
    long StudyMaterialId) : IRequest;
