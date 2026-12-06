using Batazo.Domain.Pools;

namespace Batazo.Domain.Tests;

public sealed class PoolsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 18, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(5, 3, 1)]
    [InlineData(3, 3, 1)]
    [InlineData(2, 1, 0)]
    [InlineData(0, 0, 0)]
    public void ScoringRules_accepts_valid_monotonic_non_negative_values(int exact, int diff, int outcome)
    {
        var result = ScoringRules.Create(exact, diff, outcome);
        Assert.True(result.IsSuccess);
        Assert.Equal(exact, result.Value.ExactPoints);
        Assert.Equal(diff, result.Value.DifferencePoints);
        Assert.Equal(outcome, result.Value.OutcomePoints);
    }

    [Theory]
    [InlineData(3, 5, 1)]
    [InlineData(5, 1, 2)]
    [InlineData(5, 3, -1)]
    [InlineData(-1, -1, -1)]
    public void ScoringRules_rejects_invalid_values(int exact, int diff, int outcome)
    {
        var result = ScoringRules.Create(exact, diff, outcome);
        Assert.True(result.IsFailure);
        Assert.Equal(PoolErrors.ScoringRulesInvalid, result.Error);
    }

    [Fact]
    public void InviteCodeGenerator_produces_eight_numeric_digits()
    {
        for (var i = 0; i < 20; i++)
        {
            var code = InviteCodeGenerator.Generate();
            Assert.True(InviteCodeGenerator.IsValid(code), $"Code {code} should be valid");
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567")]
    [InlineData("123456789")]
    [InlineData("1234abcd")]
    [InlineData("1234 567")]
    public void InviteCodeGenerator_rejects_invalid_codes(string? code)
    {
        Assert.False(InviteCodeGenerator.IsValid(code));
    }

    [Fact]
    public void Pool_create_trims_name_and_validates_fields()
    {
        var created = Pool.Create(
            "  Quiniela del Brete  ",
            Guid.NewGuid(),
            Guid.NewGuid(),
            "01234567",
            ScoringRules.Default,
            Now);

        Assert.True(created.IsSuccess);
        Assert.Equal("Quiniela del Brete", created.Value.Name);
        Assert.Equal("01234567", created.Value.InviteCode);
        Assert.Equal(5, created.Value.ScoringRules.ExactPoints);
        Assert.Equal(3, created.Value.ScoringRules.DifferencePoints);
        Assert.Equal(1, created.Value.ScoringRules.OutcomePoints);
    }

    [Fact]
    public void Pool_create_rejects_empty_or_too_long_name_and_bad_invite_code()
    {
        var empty = Pool.Create("   ", Guid.NewGuid(), Guid.NewGuid(), "12345678", ScoringRules.Default, Now);
        Assert.True(empty.IsFailure);
        Assert.Equal(PoolErrors.NameRequired, empty.Error);

        var tooLong = Pool.Create(new string('A', 101), Guid.NewGuid(), Guid.NewGuid(), "12345678", ScoringRules.Default, Now);
        Assert.True(tooLong.IsFailure);
        Assert.Equal(PoolErrors.NameTooLong, tooLong.Error);

        var badCode = Pool.Create("Amigos", Guid.NewGuid(), Guid.NewGuid(), "ABC12345", ScoringRules.Default, Now);
        Assert.True(badCode.IsFailure);
        Assert.Equal(PoolErrors.InviteCodeInvalid, badCode.Error);
    }

    [Fact]
    public void Pool_regenerate_invite_code_validates_and_updates()
    {
        var pool = Pool.Create("Amigos", Guid.NewGuid(), Guid.NewGuid(), "11111111", ScoringRules.Default, Now).Value;

        var invalid = pool.RegenerateInviteCode("123");
        Assert.True(invalid.IsFailure);
        Assert.Equal(PoolErrors.InviteCodeInvalid, invalid.Error);
        Assert.Equal("11111111", pool.InviteCode);

        var valid = pool.RegenerateInviteCode("87654321");
        Assert.True(valid.IsSuccess);
        Assert.Equal("87654321", pool.InviteCode);
    }
}
