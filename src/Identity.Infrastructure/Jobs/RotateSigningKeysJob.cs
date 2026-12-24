using Identity.Application.Contracts.Repository;
using Identity.Domain.Aggregates;
using Identity.Infrastructure.Interfaces;
using Identity.Infrastructure.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace Identity.Infrastructure.Jobs;

[DisallowConcurrentExecution]
internal sealed class RotateSigningKeysJob(
    ISigningKeyRepository signingKeyRepository,
    IRsaKeyGenerator rsaKeyGenerator,
    IUnitOfWork unitOfWork,
    IOptions<SigningKeySettings> settings,
    TimeProvider timeProvider,
    ILogger<RotateSigningKeysJob> logger)
    : IJob
{
    private const string Kty = "RSA";
    private const string Use = "sig";
    private const string Alg = "RS256";

    public async Task Execute(IJobExecutionContext jobContext)
    {
        var ct = jobContext.CancellationToken;

        try
        {
            var options = settings.Value;
            var now = timeProvider.GetUtcNow().UtcDateTime;

            var current = await signingKeyRepository.GetCurrentAsync(ct);
            var pending = await signingKeyRepository.GetPendingAsync(ct);

            if (current is null && pending is null)
            {
                var created = await CreateKeyAsync(isCurrent: true, ct);
                logger.LogInformation("No signing key existed. Created {Kid}.", created.Kid);
            }
            else if (current is null)
            {
                pending!.Promote();
                logger.LogInformation("No signing key was current. Promoted {Kid}.", pending.Kid);
            }
            else if (pending is null && now - current.Created >= options.RotationInterval - options.PublishLead)
            {
                var created = await CreateKeyAsync(isCurrent: false, ct);
                logger.LogInformation(
                    "Published signing key {Kid}. It replaces {CurrentKid} once it has been in the JWKS for {PublishLead}.",
                    created.Kid, current.Kid, options.PublishLead);
            }
            else if (pending is not null
                     && now - pending.Created >= options.PublishLead
                     && now - current.Created >= options.RotationInterval)
            {
                await unitOfWork.ExecuteInTransactionAsync(async token =>
                {
                    current.Retire(now, options.RetirementGracePeriod);
                    await unitOfWork.SaveChangesAsync(token);
                    pending.Promote();
                    await unitOfWork.SaveChangesAsync(token);
                }, ct);

                logger.LogInformation(
                    "Rotated signing key {OldKid} to {NewKid}. {OldKid} stays in the JWKS until {ExpiresAt:o}.",
                    current.Kid, pending.Kid, current.Kid, current.ExpiresAt);
            }

            foreach (var purgeable in await signingKeyRepository.GetPurgeableAsync(now, ct))
            {
                signingKeyRepository.Delete(purgeable);
                logger.LogInformation(
                    "Purged signing key {Kid}, which left the JWKS at {ExpiresAt:o}.", purgeable.Kid, purgeable.ExpiresAt);
            }

            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error rotating signing keys");
        }
    }

    private async Task<SigningKey> CreateKeyAsync(bool isCurrent, CancellationToken ct)
    {
        var generated = rsaKeyGenerator.GenerateKey(settings.Value.KeySize);

        var key = new SigningKey(
            Guid.NewGuid(),
            generated.Kid,
            generated.N,
            generated.E,
            Kty,
            Use,
            Alg,
            generated.Pkcs8PrivateKey,
            isCurrent);

        await signingKeyRepository.CreateAsync(key, ct);
        return key;
    }
}
