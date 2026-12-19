using Identity.Application.Abstractions;
using Identity.Domain.Aggregates;

internal sealed class UserByTagWithChainSpec : Specification<User>
{
    public UserByTagWithChainSpec(string userTag)
        : base(u => u.Deleted == null && u.UserTag == userTag)
    {
        AddIncludes($"{nameof(User.Devices)}");
        AddIncludes($"{nameof(User.AccountKeyRotations)}");
    }
}
