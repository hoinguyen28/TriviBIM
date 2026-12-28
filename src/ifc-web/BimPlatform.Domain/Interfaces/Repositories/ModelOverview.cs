using BimPlatform.Domain.Entities;

namespace BimPlatform.Domain.Interfaces.Repositories;

/// <summary><paramref name="LatestVersion"/> has the highest number and is loaded with its uploader.</summary>
public record ModelOverview(Model Model, int VersionCount, ModelVersion? LatestVersion);
