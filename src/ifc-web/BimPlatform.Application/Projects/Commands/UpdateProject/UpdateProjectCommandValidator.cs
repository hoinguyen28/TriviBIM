using BimPlatform.Application.Projects.Rules;
using FluentValidation;

namespace BimPlatform.Application.Projects.Commands.UpdateProject;

public class UpdateProjectCommandValidator : AbstractValidator<UpdateProjectCommand>
{
    public UpdateProjectCommandValidator()
    {
        RuleFor(x => x.Name).ProjectName();
        RuleFor(x => x.Description).ProjectDescription();
    }
}
