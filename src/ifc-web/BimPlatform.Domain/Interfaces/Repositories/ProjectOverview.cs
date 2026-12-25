using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;

namespace BimPlatform.Domain.Interfaces.Repositories;

/// <summary>A project as one user sees it. <paramref name="MemberRole"/> is null for a user who is no member.</summary>
public record ProjectOverview(Project Project, ProjectRole? MemberRole, int IfcFileCount);
