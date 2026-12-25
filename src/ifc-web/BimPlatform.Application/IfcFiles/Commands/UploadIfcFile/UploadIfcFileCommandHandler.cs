using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using BimPlatform.Domain.ValueObjects;
using MediatR;

namespace BimPlatform.Application.IfcFiles.Commands.UploadIfcFile;

public class UploadIfcFileCommandHandler : IRequestHandler<UploadIfcFileCommand, IfcFileDto>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IIfcFileRepository _ifcFileRepository;
    private readonly IFileStorageService _fileStorage;
    private readonly IIfcParsingQueue _parsingQueue;

    public UploadIfcFileCommandHandler(
        IProjectRepository projectRepository,
        IIfcFileRepository ifcFileRepository,
        IFileStorageService fileStorage,
        IIfcParsingQueue parsingQueue)
    {
        _projectRepository = projectRepository;
        _ifcFileRepository = ifcFileRepository;
        _fileStorage = fileStorage;
        _parsingQueue = parsingQueue;
    }

    public async Task<IfcFileDto> Handle(UploadIfcFileCommand request, CancellationToken ct)
    {
        var project = await _projectRepository.GetByIdAsync(request.ProjectId, ct)
            ?? throw new ProjectNotFoundException(request.ProjectId);

        var containerPath = $"projects/{project.Id}/ifc";
        var storagePath = await _fileStorage.SaveAsync(request.FileStream, request.FileName, containerPath, ct);

        var ifcFile = new IfcFile(
            project.Id,
            request.FileName,
            new FilePath(storagePath),
            new FileSize(request.FileSizeInBytes));

        await _ifcFileRepository.AddAsync(ifcFile, ct);
        await _parsingQueue.EnqueueAsync(ifcFile.Id, ct);

        return ToDto(ifcFile);
    }

    private static IfcFileDto ToDto(IfcFile f) => new(
        f.Id, f.ProjectId, f.OriginalFileName,
        f.SizeInBytes.Value, f.SizeInBytes.ToHumanReadable(),
        f.Status.ToString(), f.ParseErrorMessage,
        f.CreatedAt, f.UpdatedAt);
}
