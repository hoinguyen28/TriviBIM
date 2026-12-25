using BimPlatform.Application.Projects.Rules;
using FluentValidation;

namespace BimPlatform.Application.Projects.Commands.CreateProject;

public class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator()
    {
        RuleFor(x => x.Name).ProjectName();
        RuleFor(x => x.Description).ProjectDescription();
    }
}
