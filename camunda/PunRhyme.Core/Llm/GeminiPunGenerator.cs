namespace PunRhyme.Core.Llm;

public sealed class GeminiPunGenerator(GeminiClient gemini) : IPunGenerator
{
    public const int Count = 8;

    private sealed record Answer(List<string> Puns);

    public async Task<IReadOnlyList<PunCandidate>> GenerateAsync(RhymeRequest request, CancellationToken ct = default)
    {
        var lang = RhymeRules.LanguageName(request.Language);
        var prompt = $$"""
            Come up with {{Count}} different pun ideas, in {{lang}}, for a {{lang}} Christmas gift rhyme.
            The gift is "{{request.Item}}". Each idea is one short sentence describing the word play (a real pun, not an anti-pun),
            that hints at the gift without naming it. It must work in {{lang}}. Tone: a kind children's fairy tale.
            Answer only with JSON: {"puns": ["...", "..."]}
            """;

        var answer = await gemini.GenerateJsonAsync<Answer>(prompt, temperature: 1.2, ct);
        return answer.Puns.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => new PunCandidate(p.Trim())).ToList();
    }
}
