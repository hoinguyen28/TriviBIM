using BimPlatform.Domain.Entities;
using MediatR;

namespace BimPlatform.Application.ModelVersions.Commands.ParseModelVersion;

/// <summary>Throws only when the work has to be tried again because the database or the storage is away.</summary>
public record ParseModelVersionCommand(ParseJob Job) : IRequest;
