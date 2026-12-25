using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;

namespace BimPlatform.Application.IfcFiles.Queries.DownloadIfcFile;

public class DownloadIfcFileQueryHandler : IRequestHandler<DownloadIfcFileQuery, DownloadIfcFileResult>
{
    private readonly IIfcFileRepository _ifcFileRepository;
    private readonly IFileStorageService _fileStorage;

    public DownloadIfcFileQueryHandler(IIfcFileRepository ifcFileRepository, IFileStorageService fileStorage)
    {
        _ifcFileRepository = ifcFileRepository;
        _fileStorage = fileStorage;
    }

    public async Task<DownloadIfcFileResult> Handle(DownloadIfcFileQuery request, CancellationToken ct)
    {
        var file = await _ifcFileRepository.GetInProjectAsync(request.ProjectId, request.Id, ct)
            ?? throw new IfcFileNotFoundException(request.Id);

        var stream = await _fileStorage.GetAsync(file.StoragePath.Value, ct);
        return new DownloadIfcFileResult(stream, file.OriginalFileName);
    }
}
