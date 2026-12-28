using BimPlatform.Domain.Interfaces.Repositories;

namespace BimPlatform.Application.DTOs;

public record ModelDto(Guid Id, string Name, int VersionCount, ModelVersionDto? LatestVersion, DateTime CreatedAt)
{
    public static ModelDto From(ModelOverview overview) => new(
        overview.Model.Id, overview.Model.Name, overview.VersionCount,
        overview.LatestVersion is { } latest ? ModelVersionDto.From(latest) : null,
        overview.Model.CreatedAt);
}
