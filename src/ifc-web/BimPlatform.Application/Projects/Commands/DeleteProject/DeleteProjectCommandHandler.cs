using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;

namespace BimPlatform.Application.Projects.Commands.DeleteProject;

public class DeleteProjectCommandHandler : IRequestHandler<DeleteProjectCommand>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IUnusedFileCleanup _cleanup;

    public DeleteProjectCommandHandler(IProjectRepository projectRepository, IUnusedFileCleanup cleanup)
    {
        _projectRepository = projectRepository;
        _cleanup = cleanup;
    }

    public async Task Handle(DeleteProjectCommand request, CancellationToken ct)
    {
        if (!await _projectRepository.TryDeleteAsync(request.Id, ct))
            throw new ProjectNotFoundException(request.Id);
        _cleanup.Request();
    }
}
