using Business.DTOs;
using FluentValidation;

namespace Business.Validators;

public class CreateOrUpdateCategoryDtoValidator : AbstractValidator<CreateOrUpdateCategoryDto>
{
    public CreateOrUpdateCategoryDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Kategori adı zorunludur.")
            .MaximumLength(80).WithMessage("Kategori adı en fazla 80 karakter olabilir.");

        RuleFor(x => x.Description)
            .MaximumLength(400).WithMessage("Kategori açıklaması en fazla 400 karakter olabilir.");
    }
}
