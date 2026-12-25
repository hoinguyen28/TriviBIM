using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.IfcFiles.Queries.GetIfcFile;

public class GetIfcFileQueryHandler : IRequestHandler<GetIfcFileQuery, IfcFileDto>
{
    private readonly IIfcFileRepository _ifcFileRepository;

    public GetIfcFileQueryHandler(IIfcFileRepository ifcFileRepository)
        => _ifcFileRepository = ifcFileRepository;

    public async Task<IfcFileDto> Handle(GetIfcFileQuery request, CancellationToken ct)
    {
        var file = await _ifcFileRepository.GetInProjectAsync(request.ProjectId, request.Id, ct)
            ?? throw new IfcFileNotFoundException(request.Id);

        return ToDto(file);
    }

    internal static IfcFileDto ToDto(IfcFile f) => new(
        f.Id, f.ProjectId, f.OriginalFileName,
        f.SizeInBytes.Value, f.SizeInBytes.ToHumanReadable(),
        f.Status.ToString(), f.ParseErrorMessage,
        f.CreatedAt, f.UpdatedAt);
}
