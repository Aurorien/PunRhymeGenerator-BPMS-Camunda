namespace PunRhyme.Core.Llm;

public sealed class GeminiJudge(GeminiClient gemini) : IJudge
{
    private sealed record Answer(int Index, int Score, string Reason);

    public async Task<Verdict> JudgeAsync(RhymeRequest request, IReadOnlyList<RhymeCandidate> rhymes, CancellationToken ct = default)
    {
        if (rhymes.Count == 0)
        {
            throw new ArgumentException("No rhymes to judge", nameof(rhymes));
        }

        var lang = RhymeRules.LanguageName(request.Language);
        var numbered = string.Join("\n\n", rhymes.Select((r, i) => $"{i}:\n{r.Text}"));
        var prompt = $$"""
            You judge {{lang}} Christmas gift rhymes for the gift "{{request.Item}}".
            Good rhymes are funny puns that hint at the gift without naming it, rhyme well in {{lang}}, and are kind.
            {{numbered}}
            Pick the best one and score it from 1 (bad) to 10 (excellent). Give a one-sentence reason in {{lang}}.
            Answer only with JSON: {"index": <number>, "score": <number>, "reason": "..."}
            """;

        var answer = await gemini.GenerateJsonAsync<Answer>(prompt, temperature: 0.2, ct);
        var best = rhymes[Math.Clamp(answer.Index, 0, rhymes.Count - 1)];
        return new Verdict(best, Math.Clamp(answer.Score, 1, 10), answer.Reason);
    }
}
