using Business.DTOs;
using FluentValidation;

namespace Business.Validators;

public class CreateNotebookItemDtoValidator : AbstractValidator<CreateNotebookItemDto>
{
    public CreateNotebookItemDtoValidator()
    {
        RuleFor(x => x.ItemName)
            .NotEmpty().WithMessage("Malzeme veya ürün adı zorunludur.")
            .MaximumLength(150).WithMessage("Ürün adı en fazla 150 karakter olabilir.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Miktar 0'dan büyük olmalıdır.");

        RuleFor(x => x.Unit)
            .NotEmpty().WithMessage("Birim zorunludur.")
            .MaximumLength(30).WithMessage("Birim en fazla 30 karakter olabilir.");
    }
}

public class AddMissingFromRecipeDtoValidator : AbstractValidator<AddMissingFromRecipeDto>
{
    public AddMissingFromRecipeDtoValidator()
    {
        RuleFor(x => x.RecipeId)
            .GreaterThan(0).WithMessage("Geçerli bir tarif kimliği belirtilmelidir.");
    }
}
