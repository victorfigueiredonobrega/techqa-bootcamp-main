using NUnit.Framework;
using PixelVault.Payment.Domain;
using PixelVault.Payment.Services;

namespace PixelVault.UnitTests.Answers;

[TestFixture]
public class Answers01
{
    [Test]
    public void Assess_MidSizedAmountWithDisposableEmail_ReturnsScoreOf45()
    {
        var fraudScorer = new FraudScorer();

        var input = new FraudCheckInput(
            Amount: 750.00m,
            CustomerEmail: "player@mailinator.com",
            PreviousAttemptsWithCard: new List<PaymentTransaction>(),
            Now: new DateTimeOffset(2026, 11, 4, 12, 0, 0, TimeSpan.Zero));

        var assessment = fraudScorer.Assess(input);

        Assert.That(assessment.Score, Is.EqualTo(45));
    }

    [Test]
    public void Assess_LargeAmountWithOnePreviousAttempt_ReturnsScoreOf40()
    {
        var fraudScorer = new FraudScorer();

        var now = new DateTimeOffset(2026, 11, 4, 12, 0, 0, TimeSpan.Zero);

        var previousAttempt = new PaymentTransaction
        {
            Status = PaymentStatus.Declined,
            CreatedAt = now.AddMinutes(-5)
        };

        var input = new FraudCheckInput(
            Amount: 1250.00m,
            CustomerEmail: "player@example.com",
            PreviousAttemptsWithCard: new List<PaymentTransaction> { previousAttempt },
            Now: now);

        var assessment = fraudScorer.Assess(input);

        Assert.That(assessment.Score, Is.EqualTo(40));
    }

    [Test]
    public void Assess_LargeAmountWithDisposableEmail_ReturnsScoreOf65()
    {
        var fraudScorer = new FraudScorer();

        var input = new FraudCheckInput(
            Amount: 1500.00m,
            CustomerEmail: "player@mailinator.com",
            PreviousAttemptsWithCard: new List<PaymentTransaction>(),
            Now: new DateTimeOffset(2026, 11, 4, 12, 0, 0, TimeSpan.Zero));

        var assessment = fraudScorer.Assess(input);

        Assert.That(assessment.Score, Is.EqualTo(65));
    }

    [Test]
    public void Assess_BoundaryAmounts_ScoresAndReasonsMatchThresholds()
    {
        var fraudScorer = new FraudScorer();
        var now = new DateTimeOffset(2026, 11, 4, 12, 0, 0, TimeSpan.Zero);

        var at500 = fraudScorer.Assess(new FraudCheckInput(500.00m, "player@example.com", new List<PaymentTransaction>(), now));
        Assert.That(at500.Score, Is.EqualTo(20));
        Assert.That(at500.IsBlocked, Is.False);
        Assert.That(at500.Reasons, Is.EqualTo(new[] { "Amount of $500 or more" }));

        var below500 = fraudScorer.Assess(new FraudCheckInput(499.99m, "player@example.com", new List<PaymentTransaction>(), now));
        Assert.That(below500.Score, Is.EqualTo(0));
        Assert.That(below500.Reasons, Is.Empty);

        var at1000 = fraudScorer.Assess(new FraudCheckInput(1000.00m, "player@example.com", new List<PaymentTransaction>(), now));
        Assert.That(at1000.Score, Is.EqualTo(40));
        Assert.That(at1000.Reasons, Is.EqualTo(new[] { "Amount of $1,000 or more" }));
    }

    [Test]
    public void Assess_BoundaryAttemptsAndDeclines_BlocksAt70AndIncludesAllReasons()
    {
        var fraudScorer = new FraudScorer();
        var now = new DateTimeOffset(2026, 11, 4, 12, 0, 0, TimeSpan.Zero);

        var attempts = new List<PaymentTransaction>
        {
            new() { Status = PaymentStatus.Declined, CreatedAt = now.AddMinutes(-9) },
            new() { Status = PaymentStatus.Declined, CreatedAt = now.AddMinutes(-5) },
            new() { Status = PaymentStatus.Failed, CreatedAt = now.AddMinutes(-1) },
            new() { Status = PaymentStatus.Declined, CreatedAt = now.AddHours(-24) }
        };

        var assessment = fraudScorer.Assess(new FraudCheckInput(100.00m, "player@example.com", attempts, now));

        Assert.That(assessment.Score, Is.EqualTo(70));
        Assert.That(assessment.IsBlocked, Is.True);
        Assert.That(assessment.Reasons, Is.EqualTo(new[]
        {
            "3 attempts with this card in the last 10 minutes",
            "2 declined attempts with this card in the last 24 hours"
        }));
    }

    [Test]
    public void Assess_DisposableEmail_Adds25PointsAndReason()
    {
        var fraudScorer = new FraudScorer();
        var now = new DateTimeOffset(2026, 11, 4, 12, 0, 0, TimeSpan.Zero);

        var assessment = fraudScorer.Assess(new FraudCheckInput(100.00m, "PLAYER@MAILINATOR.COM", new List<PaymentTransaction>(), now));

        Assert.That(assessment.Score, Is.EqualTo(25));
        Assert.That(assessment.IsBlocked, Is.False);
        Assert.That(assessment.Reasons, Is.EqualTo(new[] { "Disposable email address" }));
    }
}
