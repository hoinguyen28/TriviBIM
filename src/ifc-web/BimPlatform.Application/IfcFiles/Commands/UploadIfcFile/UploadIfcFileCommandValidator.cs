using BimPlatform.Application.Common.Validation;
using FluentValidation;

namespace BimPlatform.Application.IfcFiles.Commands.UploadIfcFile;

public class UploadIfcFileCommandValidator : AbstractValidator<UploadIfcFileCommand>
{
    public const int MaxFileNameLength = 500;
    private const long MaxFileSizeBytes = 500_000_000; // 500 MB

    public UploadIfcFileCommandValidator()
    {
        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("File name is required.")
            .Must(name => name.EndsWith(".ifc", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Only .ifc files are accepted.")
            .Must(name => TextRules.IsOptionalText(name, MaxFileNameLength))
            .WithMessage($"The file name must not exceed {MaxFileNameLength} characters.");

        RuleFor(x => x.FileSizeInBytes)
            .GreaterThan(0).WithMessage("File must not be empty.")
            .LessThanOrEqualTo(MaxFileSizeBytes).WithMessage("File size must not exceed 500 MB.");
    }
}
