using BimPlatform.Application.Common.Interfaces;
using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using BimPlatform.Domain.ValueObjects;
using MediatR;

namespace BimPlatform.Application.ModelVersions.Commands.UploadModelVersion;

public class UploadModelVersionCommandHandler(
    IModelVersionRepository versions, IIfcParsingQueue parsingQueue, ICurrentUserService currentUser)
    : IRequestHandler<UploadModelVersionCommand, ModelVersionDto>
{
    public async Task<ModelVersionDto> Handle(UploadModelVersionCommand request, CancellationToken ct)
    {
        var file = request.File!;
        var id = await versions.AddAsync(new NewModelVersion(
            request.ProjectId, request.ModelId, request.FileName!, new FilePath(file.StoragePath), new FileSize(file.SizeInBytes),
            file.Sha256, request.Note ?? string.Empty, currentUser.AccountId), ct);
        parsingQueue.Enqueue(id);

        var version = await versions.GetAsync(request.ProjectId, request.ModelId, id, ct)
            ?? throw new ModelVersionNotFoundException(id);
        return ModelVersionDto.From(version);
    }
}
