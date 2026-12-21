using FluentValidation;

namespace ChatDocs.Api.Features.Documents.Upload;

public class UploadDocumentValidator
    : AbstractValidator<UploadDocumentCommand>
{
    public UploadDocumentValidator()
    {
        RuleFor(x => x.File)
            .NotNull()
            .WithMessage("PDF file is required.");

        RuleFor(x => x.File)
            .Must(file => file is { Length: > 0 })
            .When(x => x.File is not null)
            .WithMessage("File cannot be empty.");

        RuleFor(x => x.File)
            .Must(file => file is null || file.Length <= 10 * 1024 * 1024)
            .WithMessage("File cannot exceed 10 MB.");

        RuleFor(x => x.File)
            .Must(file => file is null ||
                Path.GetExtension(file.FileName)
                    .Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Only PDF files are allowed.");
    }
}