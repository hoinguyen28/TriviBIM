using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;

namespace BimPlatform.Application.Projects.Commands.DeleteProject;

public class DeleteProjectCommandHandler : IRequestHandler<DeleteProjectCommand>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IFileStorageService _fileStorage;

    public DeleteProjectCommandHandler(IProjectRepository projectRepository, IFileStorageService fileStorage)
    {
        _projectRepository = projectRepository;
        _fileStorage = fileStorage;
    }

    public async Task Handle(DeleteProjectCommand request, CancellationToken ct)
    {
        if (!await _projectRepository.TryDeleteAsync(request.Id, ct))
            throw new ProjectNotFoundException(request.Id);
        await _fileStorage.DeleteContainerAsync($"projects/{request.Id}", ct);
    }
}
