namespace PunRhyme.Core;

/// <summary>The rules a finished rhyme must follow. Shared by the LLM prompts and the code check.</summary>
public static class RhymeRules
{
    public const int MaxWords = 12;
    public const int MaxSyllableDifference = 3;

    /// <summary>The judge's score (1–10) a rhyme needs to be approved.</summary>
    public const int MinApprovedScore = 6;

    // From the original prompt: these words (and their variants) must never appear.
    public static readonly string[] BannedSwedish =
    [
        "dold", "hemlighet", "jud", "lovar", "skärpt", "annars", "skylla", "troll", "trollen", "mysterium",
        "svag", "små", "far", "mor", "syster", "bror", "kusin", "dig", "ditt", "din", "strid", "porr", "sex",
    ];

    public static readonly string[] BannedEnglish =
    [
        "hidden", "secret", "jew", "promise", "sharp", "otherwise", "blame", "troll", "trolls", "mystery",
        "weak", "small", "father", "mother", "sister", "brother", "cousin", "you", "your", "fight", "porn", "sex",
    ];

    public static string[] Banned(string language) => language == "sv" ? BannedSwedish : BannedEnglish;

    public static string LanguageName(string language) => language == "sv" ? "Swedish" : "English";
}
