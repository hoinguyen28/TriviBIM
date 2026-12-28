using BimPlatform.Application.Common.Validation;
using BimPlatform.Domain.Enums;
using FluentValidation;

namespace BimPlatform.Application.IfcModels.Queries.GetIfcElements;

/// <summary>Errors carry the names of the query values in the address.</summary>
public class GetIfcElementsQueryValidator : AbstractValidator<GetIfcElementsQuery>
{
    private const int MaxTextLength = 500;

    public GetIfcElementsQueryValidator()
    {
        RuleFor(x => x.TypeFilter).Must(IsElementType).OverridePropertyName("type").WithMessage("Unknown element type.");
        RuleFor(x => x.StoreyFilter).Must(IsText).OverridePropertyName("storey").WithMessage("The storey is not valid.");
        RuleFor(x => x.SearchTerm).Must(IsText).OverridePropertyName("search").WithMessage("The search text is not valid.");
        RuleFor(x => x.Tag).Must(IsText).OverridePropertyName("tag").WithMessage("The tag is not valid.");
        RuleFor(x => x.GlobalId).Must(IsText).OverridePropertyName("globalId").WithMessage("The GlobalId is not valid.");
        RuleFor(x => x.PageSize).GreaterThan(0).OverridePropertyName("pageSize");
        RuleFor(x => x.PageNumber).GreaterThan(0)
            .Must((query, page) => (page - 1L) * query.PageSize <= int.MaxValue)
            .OverridePropertyName("page").WithMessage("The page is not valid.");
    }

    private static bool IsText(string? value) => TextRules.IsOptionalText(value, MaxTextLength);

    private static bool IsElementType(string? value)
        => string.IsNullOrWhiteSpace(value) || Enum.GetNames<IfcElementType>().Contains(value, StringComparer.OrdinalIgnoreCase);
}
