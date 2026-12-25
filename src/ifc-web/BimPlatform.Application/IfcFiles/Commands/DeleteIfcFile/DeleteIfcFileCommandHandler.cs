using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;

namespace BimPlatform.Application.IfcFiles.Commands.DeleteIfcFile;

public class DeleteIfcFileCommandHandler : IRequestHandler<DeleteIfcFileCommand>
{
    private readonly IIfcFileRepository _ifcFileRepository;
    private readonly IFileStorageService _fileStorage;

    public DeleteIfcFileCommandHandler(IIfcFileRepository ifcFileRepository, IFileStorageService fileStorage)
    {
        _ifcFileRepository = ifcFileRepository;
        _fileStorage = fileStorage;
    }

    public async Task Handle(DeleteIfcFileCommand request, CancellationToken ct)
    {
        var ifcFile = await _ifcFileRepository.GetInProjectAsync(request.ProjectId, request.Id, ct)
            ?? throw new IfcFileNotFoundException(request.Id);

        // The row goes first: a stored file without a row is only wasted space, a row without its file is a broken file.
        if (!await _ifcFileRepository.TryDeleteAsync(ifcFile.Id, ct))
            throw new IfcFileNotFoundException(request.Id);
        await _fileStorage.DeleteAsync(ifcFile.StoragePath.Value, ct);
    }
}
