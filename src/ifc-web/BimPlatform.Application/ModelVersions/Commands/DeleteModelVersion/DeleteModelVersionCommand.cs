using MediatR;

namespace BimPlatform.Application.ModelVersions.Commands.DeleteModelVersion;

public record DeleteModelVersionCommand(Guid ProjectId, Guid ModelId, Guid Id) : IRequest;
