namespace Identity.Infrastructure.Settings;

public sealed class SigningKeySettings
{
    public int KeySize { get; set; } = 2048;

    /// <summary>
    /// How long a key signs for before the rotation job replaces it. The Quartz trigger must
    /// fire well inside this, or rotation drifts by up to one trigger interval.
    /// </summary>
    public TimeSpan RotationInterval { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// How long the next key is published in the JWKS before it starts signing. Must exceed the
    /// services' JWKS refresh interval plus margin, so they have fetched it before tokens carry its kid.
    /// Must not exceed <see cref="RotationInterval"/>.
    /// </summary>
    public TimeSpan PublishLead { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// How long a retired key stays in the JWKS. Must be at least the access token lifetime plus
    /// validator clock skew. Below that, tokens are orphaned before their own exp and a consumer
    /// cannot recover by refetching, because the key is gone rather than merely unknown.
    /// </summary>
    public TimeSpan RetirementGracePeriod { get; set; } = TimeSpan.FromMinutes(20);
}
