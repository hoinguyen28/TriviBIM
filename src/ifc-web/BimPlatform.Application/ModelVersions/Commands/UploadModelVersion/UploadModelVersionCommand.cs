using BimPlatform.Application.DTOs;
using BimPlatform.Application.ModelVersions.Services;
using MediatR;

namespace BimPlatform.Application.ModelVersions.Commands.UploadModelVersion;

/// <summary><paramref name="File"/> is null when the form had none. The sender disposes it.</summary>
public record UploadModelVersionCommand(Guid ProjectId, Guid ModelId, string? FileName, ReceivedFile? File, string? Note)
    : IRequest<ModelVersionDto>;
