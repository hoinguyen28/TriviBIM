using BimPlatform.Application.Common.Validation;
using FluentValidation;

namespace BimPlatform.Application.Projects.Rules;

public static class ProjectRuleExtensions
{
    public const int MaxNameLength = 200;
    public const int MaxDescriptionLength = 1000;

    public static IRuleBuilderOptions<T, string?> ProjectName<T>(this IRuleBuilder<T, string?> rule)
        => rule.Must(value => TextRules.IsRequiredText(value, MaxNameLength))
            .WithMessage($"Enter a project name of 1 to {MaxNameLength} characters.");

    public static IRuleBuilderOptions<T, string?> ProjectDescription<T>(this IRuleBuilder<T, string?> rule)
        => rule.Must(value => TextRules.IsOptionalText(value, MaxDescriptionLength))
            .WithMessage($"The description must not exceed {MaxDescriptionLength} characters.");
}
