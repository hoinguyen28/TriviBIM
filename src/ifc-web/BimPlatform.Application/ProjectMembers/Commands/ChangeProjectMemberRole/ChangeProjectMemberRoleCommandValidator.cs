using BimPlatform.Application.ProjectMembers.Rules;
using FluentValidation;

namespace BimPlatform.Application.ProjectMembers.Commands.ChangeProjectMemberRole;

public class ChangeProjectMemberRoleCommandValidator : AbstractValidator<ChangeProjectMemberRoleCommand>
{
    public ChangeProjectMemberRoleCommandValidator() => RuleFor(x => x.Role).ProjectRole();
}
