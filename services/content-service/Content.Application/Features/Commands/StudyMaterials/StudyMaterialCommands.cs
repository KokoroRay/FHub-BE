using Content.Application.DTOs.StudyMaterials;
using MediatR;

namespace Content.Application.Features.Commands.StudyMaterials;

public sealed record UploadStudyMaterialFileCommand(
    long UserId,
    UploadMaterialFileRequest Request,
    Stream FileStream,
    string FileName,
    string ContentType,
    long FileSizeBytes) : IRequest<StudyMaterialDto>;

public sealed record UploadStudyMaterialFilesCommand(
    long UserId,
    UploadMaterialFileRequest Request,
    IReadOnlyList<UploadMaterialFileItem> Files) : IRequest<StudyMaterialDto>;

public sealed record AddStudyMaterialLinkCommand(
    long UserId,
    AddMaterialLinkRequest Request) : IRequest<StudyMaterialDto>;

public sealed record UpdateStudyMaterialMetadataCommand(
    long UserId,
    long StudyMaterialId,
    UpdateMaterialMetadataRequest Request) : IRequest<StudyMaterialDto>;

public sealed record DeleteStudyMaterialCommand(
    long UserId,
    long StudyMaterialId) : IRequest;
