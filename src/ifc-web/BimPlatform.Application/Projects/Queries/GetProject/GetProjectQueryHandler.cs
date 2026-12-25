using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Projects.Queries.GetProject;

public class GetProjectQueryHandler : IRequestHandler<GetProjectQuery, ProjectDto>
{
    private readonly IProjectRepository _projectRepository;

    public GetProjectQueryHandler(IProjectRepository projectRepository)
        => _projectRepository = projectRepository;

    public async Task<ProjectDto> Handle(GetProjectQuery request, CancellationToken ct)
    {
        var project = await _projectRepository.GetByIdWithFilesAsync(request.Id, ct)
            ?? throw new ProjectNotFoundException(request.Id);

        return new ProjectDto(
            project.Id, project.Name, project.Description, project.OwnerId,
            project.IfcFiles.Count, project.CreatedAt, project.UpdatedAt);
    }
}
