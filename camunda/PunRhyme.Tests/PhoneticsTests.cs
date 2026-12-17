using PunRhyme.Core.Checking;

namespace PunRhyme.Tests;

public class PhoneticsTests
{
    [Theory]
    [InlineData("tid", "frid")]
    [InlineData("jul", "kul")]
    [InlineData("granen", "planen")]
    [InlineData("glögg", "mögg")]
    [InlineData("snö", "tö")]
    [InlineData("tomten", "domten")]
    [InlineData("paket", "vet")]
    public void Swedish_words_that_rhyme(string a, string b) =>
        Assert.True(Phonetics.Rhymes(a, b, "sv"));

    [Theory]
    [InlineData("granen", "boken")]   // only the unstressed "-en" matches
    [InlineData("tid", "tak")]
    [InlineData("jul", "jul")]        // same word is not a rhyme
    [InlineData("glada", "kaka")]
    public void Swedish_words_that_do_not_rhyme(string a, string b) =>
        Assert.False(Phonetics.Rhymes(a, b, "sv"));

    [Theory]
    [InlineData("tree", "free")]
    [InlineData("cake", "bake")]
    [InlineData("merry", "berry")]
    [InlineData("snow", "glow")]
    [InlineData("night", "bright")]
    [InlineData("little", "brittle")]
    [InlineData("breeze", "ease")]    // same sound, different spelling
    [InlineData("please", "trees")]
    [InlineData("sea", "tree")]
    public void English_words_that_rhyme(string a, string b) =>
        Assert.True(Phonetics.Rhymes(a, b, "en"));

    [Theory]
    [InlineData("merry", "happy")]    // only the unstressed "-y" matches
    [InlineData("cake", "cook")]
    [InlineData("tree", "tree")]
    [InlineData("cake", "back")]      // silent e changes the vowel
    public void English_words_that_do_not_rhyme(string a, string b) =>
        Assert.False(Phonetics.Rhymes(a, b, "en"));

    [Theory]
    [InlineData("jul", "sv", 1)]
    [InlineData("tomten", "sv", 2)]
    [InlineData("pepparkaka", "sv", 4)]
    [InlineData("julklappen", "sv", 3)]
    [InlineData("cake", "en", 1)]
    [InlineData("merry", "en", 2)]
    [InlineData("christmas", "en", 2)]
    [InlineData("little", "en", 2)]
    public void Counts_syllables(string word, string language, int expected) =>
        Assert.Equal(expected, Phonetics.CountSyllables(word, language));

    [Fact]
    public void Ignores_case_and_punctuation() =>
        Assert.True(Phonetics.Rhymes("Tid,", "frid!", "sv"));
}
