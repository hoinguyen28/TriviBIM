using BimPlatform.Application.Common.Validation;
using BimPlatform.Application.ModelVersions.Rules;
using FluentValidation;

namespace BimPlatform.Application.ModelVersions.Commands.UploadModelVersion;

public class UploadModelVersionCommandValidator : AbstractValidator<UploadModelVersionCommand>
{
    public UploadModelVersionCommandValidator()
    {
        RuleFor(x => x.File).Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Choose a file.")
            .Must((command, _) => command.FileName!.EndsWith(".ifc", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Only .ifc files are accepted.")
            .Must((command, _) => TextRules.IsRequiredText(command.FileName, ModelVersionRules.MaxFileNameLength))
            .WithMessage($"The file name must not exceed {ModelVersionRules.MaxFileNameLength} characters.")
            .Must(file => file!.IsCompleteIfc)
            .WithMessage("The content is not a complete IFC file.");

        RuleFor(x => x.Note).Must(note => TextRules.IsOptionalText(note, ModelVersionRules.MaxNoteLength))
            .WithMessage($"The note must not exceed {ModelVersionRules.MaxNoteLength} characters.");
    }
}
