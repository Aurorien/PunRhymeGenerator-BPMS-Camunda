namespace PunRhyme.Core.Llm;

public sealed class GeminiRhymeWriter(GeminiClient gemini) : IRhymeWriter
{
    private sealed record Answer(string Rhyme);

    public async Task<RhymeCandidate> WriteAsync(RhymeRequest request, PunCandidate pun, CancellationToken ct = default)
    {
        var lang = RhymeRules.LanguageName(request.Language);
        var prompt = $$"""
            Write one {{lang}} Christmas gift rhyme for the gift "{{request.Item}}", built on this pun: {{pun.Text}}
            Rules:
            - Exactly two lines whose last words rhyme in {{lang}}, separated by a line break.
            - Short: 8 to 10 words in total (never more than {{RhymeRules.MaxWords}}), and lines of about the same length.
            - Never mention the gift "{{request.Item}}" or any variant of it, nor the three things most closely related to it.
            - Tone: a kind children's fairy tale. Keep the pun in context.
            - Never use these words or variants of them: {{string.Join(", ", RhymeRules.Banned(request.Language))}}.
            Answer only with JSON: {"rhyme": "line one\nline two"}
            """;

        var answer = await gemini.GenerateJsonAsync<Answer>(prompt, temperature: 1.0, ct);
        return new RhymeCandidate(pun, answer.Rhyme.Trim());
    }
}
