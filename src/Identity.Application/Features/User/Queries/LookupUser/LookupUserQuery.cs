using Identity.Application.Abstractions;
using Identity.Application.Features.Device.Queries.GetDeviceChain;

namespace Identity.Application.Features.User.Queries.LookupUser;

public sealed record LookupUserQuery : IQuery<DeviceChainDto>
{
    public required string Tag { get; init; }
}
