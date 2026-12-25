using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Exceptions;

namespace BimPlatform.Application.ProjectMembers.Rules;

public static class MemberChangeResultExtensions
{
    public static void ThrowIfRefused(this MemberChangeResult result, Guid userId)
    {
        if (result == MemberChangeResult.NotFound)
            throw new ProjectMemberNotFoundException(userId);
        if (result == MemberChangeResult.LastManager)
            throw new LastManagerException();
    }
}
