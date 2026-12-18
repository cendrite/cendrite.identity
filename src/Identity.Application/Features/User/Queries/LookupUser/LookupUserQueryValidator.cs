using Cendrite.Domain.Common;
using FluentValidation;
using Identity.Domain.Common;
using Identity.Domain.Constants;

namespace Identity.Application.Features.User.Queries.LookupUser;

public class LookupUserQueryValidator : AbstractValidator<LookupUserQuery>
{
    public LookupUserQueryValidator()
    {
        RuleFor(x => x.Tag)
            .NotEmpty()
            .WithMessage(Errors.General.ValueIsEmpty(nameof(LookupUserQuery.Tag)).Description)
            .Length(UserConstants.TagLength)
            .WithMessage(Errors.General.UnexpectedValue(nameof(LookupUserQuery.Tag)).Description)
            .Must(tag => tag.All(char.IsAsciiDigit))
            .WithMessage(Errors.General.UnexpectedValue(nameof(LookupUserQuery.Tag)).Description);
    }
}
