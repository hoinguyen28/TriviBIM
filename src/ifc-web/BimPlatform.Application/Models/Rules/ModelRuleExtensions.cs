using BimPlatform.Application.Common.Validation;
using FluentValidation;

namespace BimPlatform.Application.Models.Rules;

public static class ModelRuleExtensions
{
    public const int MaxNameLength = 200;

    public static IRuleBuilderOptions<T, string?> ModelName<T>(this IRuleBuilder<T, string?> rule)
        => rule.Must(value => TextRules.IsRequiredText(value, MaxNameLength))
            .WithMessage($"Enter a model name of 1 to {MaxNameLength} characters.");
}
