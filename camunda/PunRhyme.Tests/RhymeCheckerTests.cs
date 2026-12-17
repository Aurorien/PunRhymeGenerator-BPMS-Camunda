using PunRhyme.Core;
using PunRhyme.Core.Checking;

namespace PunRhyme.Tests;

public class RhymeCheckerTests
{
    private readonly RhymeChecker _checker = new();

    private RhymeCheckResult Check(string item, string language, string text) =>
        _checker.Check(new RhymeRequest(item, language), new RhymeCandidate(new PunCandidate("pun"), text));

    [Fact]
    public void Passes_a_good_swedish_couplet()
    {
        var result = Check("pepparkaka", "sv", "Formad som en gris i juletid,\nknapras den fram i julefrid");

        Assert.True(result.Passed, string.Join("; ", result.Problems));
        Assert.Empty(result.Problems);
    }

    [Fact]
    public void Passes_a_good_english_couplet()
    {
        var result = Check("scarf", "en", "Wrap it round when winds blow wild,\ncosy, snug and mild");

        Assert.True(result.Passed, string.Join("; ", result.Problems));
    }

    [Fact]
    public void Fails_when_end_words_do_not_rhyme()
    {
        var result = Check("ljus", "sv", "Den lyser klart i vinternatt,\nsom en stjärna på ett tak");

        Assert.False(result.Passed);
        Assert.Contains(result.Problems, p => p.Contains("don't rhyme"));
    }

    [Fact]
    public void Fails_a_single_line()
    {
        var result = Check("ljus", "sv", "Den lyser klart i natt");

        Assert.False(result.Passed);
        Assert.Contains(result.Problems, p => p.Contains("couplets"));
    }

    [Fact]
    public void Fails_three_lines()
    {
        var result = Check("ljus", "sv", "Tid\nfrid\nsnö");

        Assert.Contains(result.Problems, p => p.Contains("3 line(s)"));
    }

    [Fact]
    public void Checks_both_couplets_in_four_lines()
    {
        var result = Check("ljus", "sv", "Det är jul,\nså kul,\nmycket snö,\nsen tak");

        Assert.Single(result.Problems, p => p.Contains("\"snö\" and \"tak\""));
    }

    [Fact]
    public void Fails_more_than_twelve_words()
    {
        var result = Check("ljus", "sv", "Ett två tre fyra fem sju tid,\nåtta nio tio elva tolv frid");

        Assert.Contains(result.Problems, p => p.Contains("Too many words: 13"));
    }

    [Theory]
    [InlineData("Här är en pepparkaka i juletid,\nden ger oss frid")]
    [InlineData("Pepparkakan bakas i juletid,\nden ger oss frid")]
    [InlineData("Ta en julpepparkaka i juletid,\nden ger oss frid")]
    public void Fails_when_the_item_or_a_variant_is_mentioned(string text)
    {
        var result = Check("pepparkaka", "sv", text);

        Assert.Contains(result.Problems, p => p.StartsWith("Mentions the item"));
    }

    [Theory]
    [InlineData("tomte", "Tyst i hallen han försiktigt tomtar,\nmedan natten mjukt sin glädje omtar", "tomtar")]
    [InlineData("pepparkaka", "Pepparkakor i juletid,\nden ger oss frid", "pepparkakor")]
    public void Fails_when_an_inflected_form_of_the_item_is_mentioned(string item, string text, string mention)
    {
        var result = Check(item, "sv", text);

        Assert.Contains(result.Problems, p => p.StartsWith("Mentions the item") && p.Contains(mention));
    }

    [Theory]
    [InlineData("Ett paket till dig i juletid,\nden ger oss frid", "dig")]
    [InlineData("Den svaga lampan i juletid,\nden ger oss frid", "svaga")]
    [InlineData("En hemligheten i juletid,\nden ger oss frid", "hemligheten")]
    public void Fails_on_banned_swedish_words_and_variants(string text, string bannedWord)
    {
        var result = Check("ljus", "sv", text);

        Assert.Contains(result.Problems, p => p.StartsWith("Banned words") && p.Contains(bannedWord));
    }

    [Fact]
    public void Short_banned_stems_do_not_catch_other_words()
    {
        // "far" is banned, "fart" and "fara" are not.
        var result = Check("ljus", "sv", "Med fart i juletid,\nutan fara, bara frid");

        Assert.DoesNotContain(result.Problems, p => p.StartsWith("Banned words"));
    }

    [Fact]
    public void Fails_on_banned_english_words()
    {
        var result = Check("scarf", "en", "A secret gift beneath the tree,\nfor you from me");

        Assert.Contains(result.Problems, p => p.StartsWith("Banned words") && p.Contains("secret") && p.Contains("you"));
    }

    [Fact]
    public void Fails_unbalanced_lines()
    {
        var result = Check("ljus", "sv", "Tid,\nen alldeles fantastiskt underbar julefrid");

        Assert.Contains(result.Problems, p => p.StartsWith("Unbalanced lines"));
    }

    [Fact]
    public void Reports_every_problem_at_once()
    {
        var result = Check("ljus", "sv", "Ett ljus till dig");

        Assert.False(result.Passed);
        Assert.Equal(3, result.Problems.Count); // single line, mentions item, banned word
    }
}
