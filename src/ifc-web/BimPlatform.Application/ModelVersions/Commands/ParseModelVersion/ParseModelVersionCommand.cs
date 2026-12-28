using MediatR;

namespace BimPlatform.Application.ModelVersions.Commands.ParseModelVersion;

public record ParseModelVersionCommand(Guid VersionId) : IRequest;
