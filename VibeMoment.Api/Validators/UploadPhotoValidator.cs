using FluentValidation;
using VibeMoment.Api.Models.Requests.Photo;

namespace VibeMoment.Api.Validators;

public class UploadPhotoValidator : AbstractValidator<UploadPhotoRequest>
{
    private static readonly string[] AllowedTypes = ["image/jpeg", "image/png"];
    private const long MaxSize = 10 * 1024 * 1024;
    
    public UploadPhotoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().Length(1, 256);
        RuleFor(x => x.Photo).NotNull();

        RuleFor(x => x.Photo.Length)
            .GreaterThan(0)
            .LessThanOrEqualTo(MaxSize)
            .When(x => x.Photo is not null);
        
        RuleFor(x => x.Photo.ContentType)
            .Must(t => AllowedTypes.Contains(t))
            .WithMessage("Only JPEG and PNG images are allowed")
            .When(x => x.Photo is not null);
    }
}