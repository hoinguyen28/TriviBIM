using MediatR;

namespace BimPlatform.Application.ModelVersions.Queries.DownloadModelVersion;

public record DownloadModelVersionQuery(Guid ProjectId, Guid ModelId, Guid Id) : IRequest<DownloadModelVersionResult>;
