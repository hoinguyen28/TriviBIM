using BimPlatform.Application.DTOs;
using BimPlatform.Application.IfcFiles.Queries.GetIfcFile;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.IfcFiles.Queries.GetIfcFiles;

public class GetIfcFilesQueryHandler : IRequestHandler<GetIfcFilesQuery, IReadOnlyList<IfcFileDto>>
{
    private readonly IIfcFileRepository _ifcFileRepository;

    public GetIfcFilesQueryHandler(IIfcFileRepository ifcFileRepository)
        => _ifcFileRepository = ifcFileRepository;

    public async Task<IReadOnlyList<IfcFileDto>> Handle(GetIfcFilesQuery request, CancellationToken ct)
    {
        var files = await _ifcFileRepository.GetByProjectAsync(request.ProjectId, ct);
        return files.Select(GetIfcFileQueryHandler.ToDto).ToList();
    }
}
