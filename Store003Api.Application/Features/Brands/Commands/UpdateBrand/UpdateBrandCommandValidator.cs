using FluentValidation;
using Store003Api.Domain.Enums;

namespace Store003Api.Application.Features.Brands.Commands.UpdateBrand;

public class UpdateBrandCommandValidator : AbstractValidator<UpdateBrandCommand>
{
    public UpdateBrandCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Brand Id is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Brand name is required.")
            .MaximumLength(150).WithMessage("Brand name must not exceed 150 characters.");

        RuleFor(x => x.Slug)
            .NotEmpty().WithMessage("Slug is required.")
            .MaximumLength(150).WithMessage("Slug must not exceed 150 characters.")
            .Matches(@"^[a-z0-9]+(?:-[a-z0-9]+)*$").WithMessage("Slug must be lowercase, alphanumeric, and hyphen-separated.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description must not exceed 500 characters.")
            .When(x => x.Description is not null);

        RuleFor(x => x.Status)
            .Must(s => s == StatusDataPolicy.Active || s == StatusDataPolicy.Inactive)
            .WithMessage("Status must be Active or Inactive. Use the delete endpoint to remove a brand.");
    }
}
