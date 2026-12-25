using FluentValidation;

namespace BimPlatform.Application.ProjectMembers.Rules;

public static class ProjectRoleRuleExtensions
{
    public static IRuleBuilderOptions<T, string?> ProjectRole<T>(this IRuleBuilder<T, string?> rule)
        => rule.Must(ProjectRoleNames.IsKnown).WithMessage("The role must be manager, checker, engineer or viewer.");
}
