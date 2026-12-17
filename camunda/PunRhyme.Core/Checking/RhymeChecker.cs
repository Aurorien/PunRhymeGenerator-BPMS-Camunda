namespace PunRhyme.Core.Checking;

/// <summary>
/// Code-only quality gate for a rhyme: couplets whose end words rhyme, balanced syllables,
/// at most 12 words, never naming the item, and none of the banned words.
/// </summary>
public sealed class RhymeChecker : IRhymeChecker
{
    public RhymeCheckResult Check(RhymeRequest request, RhymeCandidate rhyme)
    {
        var problems = new List<string>();
        var language = request.Language;

        var lines = rhyme.Text
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        var words = lines.SelectMany(SplitWords).ToList();

        if (lines.Count < 2 || lines.Count % 2 != 0)
        {
            problems.Add($"Expected rhyming couplets (2 or 4 lines), got {lines.Count} line(s)");
        }
        else
        {
            for (var i = 0; i < lines.Count; i += 2)
            {
                CheckCouplet(lines[i], lines[i + 1], language, problems);
            }
        }

        if (words.Count > RhymeRules.MaxWords)
        {
            problems.Add($"Too many words: {words.Count} (max {RhymeRules.MaxWords})");
        }

        var itemStems = SplitWords(request.Item).Where(p => p.Length >= 3).Select(Stem).ToList();
        var mentions = words.Where(w => itemStems.Any(w.Contains)).Distinct().ToList();
        if (mentions.Count > 0)
        {
            problems.Add($"Mentions the item: {string.Join(", ", mentions)}");
        }

        var banned = BannedWords(words, RhymeRules.Banned(language));
        if (banned.Count > 0)
        {
            problems.Add($"Banned words: {string.Join(", ", banned)}");
        }

        return new RhymeCheckResult(problems.Count == 0, problems);
    }

    private static void CheckCouplet(string first, string second, string language, List<string> problems)
    {
        var endA = SplitWords(first).LastOrDefault() ?? "";
        var endB = SplitWords(second).LastOrDefault() ?? "";
        if (!Phonetics.Rhymes(endA, endB, language))
        {
            problems.Add($"\"{endA}\" and \"{endB}\" don't rhyme");
        }

        var syllablesA = SplitWords(first).Sum(w => Phonetics.CountSyllables(w, language));
        var syllablesB = SplitWords(second).Sum(w => Phonetics.CountSyllables(w, language));
        if (Math.Abs(syllablesA - syllablesB) > RhymeRules.MaxSyllableDifference)
        {
            problems.Add($"Unbalanced lines: {syllablesA} vs {syllablesB} syllables");
        }
    }

    // Short stems match only the whole word ("far" must not catch "fart"); longer stems
    // also catch inflections ("hemligheten", "svaga").
    private static List<string> BannedWords(IEnumerable<string> words, string[] banned) =>
        words.Where(w => banned.Any(b => w == b || (b.Length >= 4 && w.StartsWith(b))))
            .Distinct()
            .ToList();

    // Inflections change the end of the word ("tomte" → "tomtar", "pepparkaka" → "pepparkakor"),
    // so match on the stem without trailing vowels.
    private static string Stem(string word)
    {
        var stem = word.TrimEnd("aeiouyåäöé".ToCharArray());
        return stem.Length >= 3 ? stem : word;
    }

    private static IEnumerable<string> SplitWords(string text) =>
        text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(Phonetics.Normalize)
            .Where(w => w.Length > 0);
}
