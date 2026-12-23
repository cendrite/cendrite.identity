namespace Identity.Application.Features.Device.Commands.ApproveLink;

public sealed record ApproveLinkRequest(string Approval, string SealedAccountStoreKey);
