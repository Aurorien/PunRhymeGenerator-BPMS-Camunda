using PunRhyme.Core;

namespace PunRhyme.Tests;

public class VerdictTests
{
    private static Verdict WithScore(int score) =>
        new(new RhymeCandidate(new PunCandidate("pun"), "rhyme"), score, "reason");

    [Theory]
    [InlineData(5, false)]
    [InlineData(6, true)]
    [InlineData(10, true)]
    public void Approved_from_the_default_minimum_score(int score, bool approved) =>
        Assert.Equal(approved, WithScore(score).IsApproved());

    [Fact]
    public void Minimum_score_can_be_raised() =>
        Assert.False(WithScore(9).IsApproved(minScore: 10));
}
