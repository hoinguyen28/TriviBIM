using MediatR;

namespace BimPlatform.Application.IfcFiles.Commands.DeleteIfcFile;

public record DeleteIfcFileCommand(Guid ProjectId, Guid Id) : IRequest;
