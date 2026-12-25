using BimPlatform.Application.Accounts.Rules;
using BimPlatform.Application.ProjectMembers.Rules;
using FluentValidation;

namespace BimPlatform.Application.ProjectMembers.Commands.AddProjectMember;

public class AddProjectMemberCommandValidator : AbstractValidator<AddProjectMemberCommand>
{
    public AddProjectMemberCommandValidator()
    {
        RuleFor(x => x.Username).Username();
        RuleFor(x => x.Role).ProjectRole();
    }
}
