using BookInventory.Models;
using FluentValidation;

namespace BookInventory.Api.Validators
{
    public class CreateBookDtoValidator : AbstractValidator<CreateBookDto>
    {
        public CreateBookDtoValidator()
        {
            RuleFor(x => x.Author).NotEmpty();
            RuleFor(x => x.BookType).NotEmpty();
            RuleFor(x => x.Condition).NotEmpty();
            RuleFor(x => x.Genre).NotEmpty();
            RuleFor(x => x.ISBN).NotEmpty();
            RuleFor(x => x.Name).NotEmpty();
            RuleFor(x => x.Publisher).NotEmpty();
            RuleFor(x => x.Summary).NotEmpty();
            // NotEmpty() on numbers rejects 0 but lets negative values through
            RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0);
            RuleFor(x => x.Price).GreaterThan(0);
        }
    }
}
