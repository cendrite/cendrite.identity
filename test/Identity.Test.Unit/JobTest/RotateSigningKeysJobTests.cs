using FakeItEasy;
using FluentAssertions;
using Identity.Application.Contracts.Repository;
using Identity.Domain.Aggregates;
using Identity.Infrastructure.Interfaces;
using Identity.Infrastructure.Jobs;
using Identity.Infrastructure.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace Cendrite.Authentication.Test.Unit.JobTest;

public class RotateSigningKeysJobTests
{
    private static readonly SigningKeySettings Settings = new()
    {
        RotationInterval = TimeSpan.FromMinutes(15),
        PublishLead = TimeSpan.FromMinutes(10),
        RetirementGracePeriod = TimeSpan.FromMinutes(20),
    };

    private readonly ISigningKeyRepository _fakeRepository = A.Fake<ISigningKeyRepository>();
    private readonly IUnitOfWork _fakeUnitOfWork = A.Fake<IUnitOfWork>();
    private readonly IRsaKeyGenerator _fakeKeyGenerator = A.Fake<IRsaKeyGenerator>();
    private readonly IJobExecutionContext _fakeJobContext = A.Fake<IJobExecutionContext>();
    private readonly FixedTimeProvider _time = new();
    private readonly RotateSigningKeysJob _sut;

    public RotateSigningKeysJobTests()
    {
        A.CallTo(() => _fakeKeyGenerator.GenerateKey(A<int>._))
            .ReturnsLazily(() => new GeneratedRsaKey(Guid.NewGuid().ToString("N"), "n", "AQAB", [1, 2, 3]));
        A.CallTo(() => _fakeUnitOfWork.ExecuteInTransactionAsync(A<Func<CancellationToken, Task>>._, A<CancellationToken>._))
            .ReturnsLazily((Func<CancellationToken, Task> work, CancellationToken ct) => work(ct));
        A.CallTo(() => _fakeRepository.GetPurgeableAsync(A<DateTime>._, A<CancellationToken>._))
            .Returns([]);

        _sut = new RotateSigningKeysJob(
            _fakeRepository,
            _fakeKeyGenerator,
            _fakeUnitOfWork,
            Options.Create(Settings),
            _time,
            A.Fake<ILogger<RotateSigningKeysJob>>());
    }

    [Fact]
    public async Task Execute_WhenNoKeys_ShouldCreateCurrentKey()
    {
        // Arrange
        Given(current: null, pending: null);
        SigningKey? created = null;
        A.CallTo(() => _fakeRepository.CreateAsync(A<SigningKey>._, A<CancellationToken>._))
            .Invokes((SigningKey key, CancellationToken _) => created = key);

        // Act
        await _sut.Execute(_fakeJobContext);

        // Assert
        created.Should().NotBeNull();
        created!.IsCurrent.Should().BeTrue();
        created.IsPending.Should().BeFalse();
    }

    [Fact]
    public async Task Execute_WhenCurrentIsYoungerThanPublishPoint_ShouldDoNothing()
    {
        // Arrange
        var current = Key(isCurrent: true);
        Given(current, pending: null);
        _time.Advance(TimeSpan.FromMinutes(4));

        // Act
        await _sut.Execute(_fakeJobContext);

        // Assert
        A.CallTo(() => _fakeRepository.CreateAsync(A<SigningKey>._, A<CancellationToken>._)).MustNotHaveHappened();
        current.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public async Task Execute_WhenCurrentReachesPublishPoint_ShouldCreatePendingKeyAndKeepCurrent()
    {
        // Arrange
        var current = Key(isCurrent: true);
        Given(current, pending: null);
        _time.Advance(TimeSpan.FromMinutes(5).Add(TimeSpan.FromSeconds(1)));
        SigningKey? created = null;
        A.CallTo(() => _fakeRepository.CreateAsync(A<SigningKey>._, A<CancellationToken>._))
            .Invokes((SigningKey key, CancellationToken _) => created = key);

        // Act
        await _sut.Execute(_fakeJobContext);

        // Assert
        created.Should().NotBeNull();
        created!.IsPending.Should().BeTrue();
        created.IsCurrent.Should().BeFalse();
        created.IsPublished(_time.GetUtcNow().UtcDateTime).Should().BeTrue();
        current.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public async Task Execute_WhenPendingIsYoungerThanPublishLead_ShouldNotPromote()
    {
        // Arrange
        var current = Key(isCurrent: true);
        var pending = Key(isCurrent: false);
        Given(current, pending);
        _time.Advance(TimeSpan.FromMinutes(9));

        // Act
        await _sut.Execute(_fakeJobContext);

        // Assert
        pending.IsPending.Should().BeTrue();
        current.IsCurrent.Should().BeTrue();
        A.CallTo(() => _fakeRepository.CreateAsync(A<SigningKey>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task Execute_WhenPendingIsPublishedLongEnoughAndCurrentIsDue_ShouldRetireCurrentAndPromotePending()
    {
        // Arrange
        var current = Key(isCurrent: true);
        var pending = Key(isCurrent: false);
        Given(current, pending);
        _time.Advance(TimeSpan.FromMinutes(15).Add(TimeSpan.FromSeconds(1)));
        var now = _time.GetUtcNow().UtcDateTime;

        // Act
        await _sut.Execute(_fakeJobContext);

        // Assert
        pending.IsCurrent.Should().BeTrue();
        current.IsCurrent.Should().BeFalse();
        current.ExpiresAt.Should().Be(now.Add(Settings.RetirementGracePeriod));
        current.IsPublished(now).Should().BeTrue();
        A.CallTo(() => _fakeUnitOfWork.ExecuteInTransactionAsync(A<Func<CancellationToken, Task>>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => _fakeRepository.CreateAsync(A<SigningKey>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task Execute_WhenOnlyPendingExists_ShouldPromoteIt()
    {
        // Arrange
        var pending = Key(isCurrent: false);
        Given(current: null, pending);

        // Act
        await _sut.Execute(_fakeJobContext);

        // Assert
        pending.IsCurrent.Should().BeTrue();
        A.CallTo(() => _fakeRepository.CreateAsync(A<SigningKey>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    private void Given(SigningKey? current, SigningKey? pending)
    {
        A.CallTo(() => _fakeRepository.GetCurrentAsync(A<CancellationToken>._)).Returns(current);
        A.CallTo(() => _fakeRepository.GetPendingAsync(A<CancellationToken>._)).Returns(pending);
    }

    private static SigningKey Key(bool isCurrent)
    {
        var key = new SigningKey(Guid.NewGuid(), Guid.NewGuid().ToString("N"), "n", "AQAB", "RSA", "sig", "RS256", [1, 2, 3], isCurrent);
        key.SetCreated();
        return key;
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now = _now.Add(by);
    }
}
