namespace PunRhyme.Core;

/// <summary>What the user asked for: a holiday rhyme about an item, in a language ("sv" or "en").</summary>
public sealed record RhymeRequest(string Item, string Language);

public sealed record PunCandidate(string Text);

public sealed record RhymeCandidate(PunCandidate Pun, string Text);

public sealed record RhymeCheckResult(bool Passed, IReadOnlyList<string> Problems);

public sealed record Verdict(RhymeCandidate Rhyme, int Score, string Reason)
{
    public bool IsApproved(int minScore = RhymeRules.MinApprovedScore) => Score >= minScore;
}
