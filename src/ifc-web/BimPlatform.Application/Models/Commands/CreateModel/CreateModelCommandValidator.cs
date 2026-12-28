using BimPlatform.Application.Models.Rules;
using FluentValidation;

namespace BimPlatform.Application.Models.Commands.CreateModel;

public class CreateModelCommandValidator : AbstractValidator<CreateModelCommand>
{
    public CreateModelCommandValidator() => RuleFor(x => x.Name).ModelName();
}
