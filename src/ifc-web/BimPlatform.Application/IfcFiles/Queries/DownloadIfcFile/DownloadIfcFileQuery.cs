using MediatR;

namespace BimPlatform.Application.IfcFiles.Queries.DownloadIfcFile;

public record DownloadIfcFileQuery(Guid ProjectId, Guid Id) : IRequest<DownloadIfcFileResult>;

public record DownloadIfcFileResult(Stream Stream, string FileName);
