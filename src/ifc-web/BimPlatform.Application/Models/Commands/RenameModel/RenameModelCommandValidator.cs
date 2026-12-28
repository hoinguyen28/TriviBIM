using BimPlatform.Application.Models.Rules;
using FluentValidation;

namespace BimPlatform.Application.Models.Commands.RenameModel;

public class RenameModelCommandValidator : AbstractValidator<RenameModelCommand>
{
    public RenameModelCommandValidator() => RuleFor(x => x.Name).ModelName();
}
