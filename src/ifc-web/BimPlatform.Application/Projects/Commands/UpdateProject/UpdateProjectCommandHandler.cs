using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using MediatR;

namespace BimPlatform.Application.Projects.Commands.UpdateProject;

public class UpdateProjectCommandHandler : IRequestHandler<UpdateProjectCommand>
{
    private readonly IProjectRepository _projectRepository;

    public UpdateProjectCommandHandler(IProjectRepository projectRepository)
        => _projectRepository = projectRepository;

    public async Task Handle(UpdateProjectCommand request, CancellationToken ct)
    {
        var project = await _projectRepository.GetByIdAsync(request.Id, ct)
            ?? throw new ProjectNotFoundException(request.Id);

        project.UpdateDetails(request.Name!.Trim(), request.Description ?? string.Empty);
        if (!await _projectRepository.TryUpdateAsync(project, ct))
            throw new ProjectNotFoundException(request.Id);
    }
}
