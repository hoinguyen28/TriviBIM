using MediatR;

namespace BimPlatform.Application.IfcFiles.Commands.ParseIfcFile;

public record ParseIfcFileCommand(Guid IfcFileId) : IRequest;
