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

        await _fileStorage.DeleteAsync(ifcFile.StoragePath.Value, ct);
        await _ifcFileRepository.DeleteAsync(ifcFile.Id, ct);
    }
}
