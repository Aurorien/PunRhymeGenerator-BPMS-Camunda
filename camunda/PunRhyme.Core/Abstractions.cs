namespace PunRhyme.Core;

public interface IPunGenerator
{
    Task<IReadOnlyList<PunCandidate>> GenerateAsync(RhymeRequest request, CancellationToken ct = default);
}

public interface IRhymeWriter
{
    Task<RhymeCandidate> WriteAsync(RhymeRequest request, PunCandidate pun, CancellationToken ct = default);
}

/// <summary>Pure code check (rhyme endings, syllables, word rules). No LLM.</summary>
public interface IRhymeChecker
{
    RhymeCheckResult Check(RhymeRequest request, RhymeCandidate rhyme);
}

public interface IJudge
{
    Task<Verdict> JudgeAsync(RhymeRequest request, IReadOnlyList<RhymeCandidate> rhymes, CancellationToken ct = default);
}
