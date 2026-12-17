namespace PunRhyme.Core.Checking;

/// <summary>
/// Spelling-based heuristics for syllables and rhyme endings in Swedish and English.
/// Not a pronunciation dictionary: good enough to catch rhymes that clearly don't rhyme.
/// </summary>
public static class Phonetics
{
    private const string SwedishVowels = "aeiouyåäöé";
    private const string EnglishVowels = "aeiouy";

    // Unstressed endings that alone don't make a rhyme ("granen"/"boken" share "en" but don't rhyme).
    private static readonly HashSet<string> SwedishWeakEndings = ["a", "e", "en", "er", "ar", "or", "et", "an", "ig", "ing", "na"];
    private static readonly HashSet<string> EnglishWeakEndings = ["y", "e", "er", "ing", "ed", "es", "en", "ey", "ie"];

    public static string Normalize(string word) =>
        new(word.ToLowerInvariant().Where(char.IsLetter).ToArray());

    public static int CountSyllables(string word, string language)
    {
        var w = Normalize(word);
        var groups = VowelGroupStarts(w, language).Count;
        if (language != "sv" && HasSilentFinalE(w) && groups > 1)
        {
            groups--;
        }
        return Math.Max(groups, w.Length > 0 ? 1 : 0);
    }

    /// <summary>True when the two words end in the same sound (and are not the same word).</summary>
    public static bool Rhymes(string a, string b, string language)
    {
        var wa = Normalize(a);
        var wb = Normalize(b);
        if (wa.Length == 0 || wb.Length == 0 || wa == wb)
        {
            return false;
        }

        var (lastA, prevA) = Endings(wa, language);
        var (lastB, prevB) = Endings(wb, language);
        if (lastA != lastB)
        {
            return false;
        }

        // A shared weak ending only counts if the syllable before it rhymes too.
        var weak = language == "sv" ? SwedishWeakEndings : EnglishWeakEndings;
        if (weak.Contains(lastA) && prevA is not null && prevB is not null)
        {
            return prevA == prevB;
        }
        return true;
    }

    /// <summary>The word from its last vowel group, and from the vowel group before that (if any).</summary>
    private static (string Last, string? Previous) Endings(string w, string language)
    {
        var sound = language == "sv" ? w : EnglishSound(w);
        var starts = VowelGroupStarts(sound, language);
        if (starts.Count == 0)
        {
            return (sound, null);
        }
        var last = sound[starts[^1]..];
        var previous = starts.Count > 1 ? sound[starts[^2]..] : null;
        return (last, previous);
    }

    // Rough English sound spelling, so "breeze"/"ease" and "sea"/"tree" compare equal:
    // drop a silent final e, and treat "ea" as "ee" and "z" as "s".
    private static string EnglishSound(string w)
    {
        var s = HasSilentFinalE(w) ? w[..^1] : w;
        return s.Replace("ea", "ee").Replace('z', 's');
    }

    private static List<int> VowelGroupStarts(string w, string language)
    {
        var vowels = language == "sv" ? SwedishVowels : EnglishVowels;
        var starts = new List<int>();
        for (var i = 0; i < w.Length; i++)
        {
            var isVowel = vowels.Contains(w[i]) && !(language != "sv" && w[i] == 'y' && i == 0);
            var prevIsVowel = i > 0 && vowels.Contains(w[i - 1]);
            if (isVowel && !prevIsVowel)
            {
                starts.Add(i);
            }
        }
        return starts;
    }

    // "cake", "tree" → silent e only after a consonant, and not "-le" ("little").
    private static bool HasSilentFinalE(string w) =>
        w.Length > 2 && w[^1] == 'e' && !EnglishVowels.Contains(w[^2]) && !w.EndsWith("le");
}
