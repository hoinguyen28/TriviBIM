using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.IfcFiles.Commands.UploadIfcFile;

public record UploadIfcFileCommand(
    Guid ProjectId,
    string FileName,
    Stream FileStream,
    long FileSizeInBytes) : IRequest<IfcFileDto>;
