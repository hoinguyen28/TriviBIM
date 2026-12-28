using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;

namespace BimPlatform.Application.ModelVersions.Queries.DownloadModelVersion;

public class DownloadModelVersionQueryHandler(IModelVersionRepository versions, IFileStorageService storage)
    : IRequestHandler<DownloadModelVersionQuery, DownloadModelVersionResult>
{
    public async Task<DownloadModelVersionResult> Handle(DownloadModelVersionQuery request, CancellationToken ct)
    {
        var version = await FindAsync(request, ct) ?? throw new ModelVersionNotFoundException(request.Id);
        try
        {
            return new DownloadModelVersionResult(storage.OpenRead(version.StoragePath.Value), version.FileName);
        }
        catch (FileNotFoundException)
        {
            // Deleted since the line above, or else the storage lost a file, which must not look like a 404.
            if (await FindAsync(request, ct) is null)
                throw new ModelVersionNotFoundException(request.Id);
            throw;
        }
    }

    private Task<Domain.Entities.ModelVersion?> FindAsync(DownloadModelVersionQuery request, CancellationToken ct)
        => versions.GetAsync(request.ProjectId, request.ModelId, request.Id, ct);
}
