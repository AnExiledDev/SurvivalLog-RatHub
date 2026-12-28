using System.Reflection;
using System.Text.RegularExpressions;
using ExiledToolkit.Kit;
using RatHub.Core;
using Xunit;

namespace RatHub.Tests;

/// <summary>Every word on screen exists in English and Chinese, and page.js asks only for words the plugin sends.</summary>
public class TextsTests
{
    private static IEnumerable<Phrase> AllPhrases()
    {
        foreach (var field in typeof(Texts).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            switch (field.GetValue(null))
            {
                case Phrase phrase:
                    yield return phrase;
                    break;
                case Counted counted:
                    yield return counted.One;
                    yield return counted.Many;
                    break;
            }
        }

        foreach (var (_, phrase) in Texts.Page) yield return phrase;

        foreach (var (_, counted) in Texts.PageCounts)
        {
            yield return counted.One;
            yield return counted.Many;
        }
    }

    private static string PageScriptText()
    {
        using var stream = typeof(TextsTests).Assembly.GetManifestResourceStream("RatHub.page.js")!;
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }

    [Fact]
    public void Every_text_has_plain_english_and_a_chinese_translation()
    {
        foreach (var phrase in AllPhrases())
        {
            Assert.False(string.IsNullOrWhiteSpace(phrase.En));
            Assert.True(phrase.En.All(ch => ch is >= ' ' and <= '~'), phrase.En);

            var hasWords = Regex.Replace(phrase.En, @"\{\d\}", "").Any(char.IsLetter);

            Assert.True(!hasWords || phrase.Zh.Any(ch => ch is >= '一' and <= '鿿'), phrase.Zh);
        }
    }

    [Fact]
    public void Both_languages_fill_in_the_same_blanks()
    {
        // The English for one writes "1" out, while the Chinese uses the same {0} for every count.
        var ones = typeof(Texts).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => field.GetValue(null)).OfType<Counted>().Select(counted => counted.One).ToHashSet();

        foreach (var phrase in AllPhrases())
        {
            if (!ones.Contains(phrase)) Assert.True(phrase.En.Contains("{0}") == phrase.Zh.Contains("{0}"), phrase.En);

            Assert.True(phrase.En.Contains("{1}") == phrase.Zh.Contains("{1}"), phrase.En);
        }
    }

    [Fact]
    public void Counts_of_one_read_as_one()
    {
        Assert.Equal("1 rat went into a cage.", Texts.Filled.Say(false, 1));
        Assert.Equal("3 rats went into cages.", Texts.Filled.Say(false, 3));
        Assert.Equal("1 rat could not go in.", Texts.FillMissed.Say(false, 1));
        Assert.Equal("Rat Hub uninstall: make room in your bag for 1 more rat. It is from a cage holding more than the normal number.", Texts.UninstallNeedsRoom.Say(false, 1));
        Assert.Equal("Rat Hub uninstall: make room in your bag for 3 more rats. They are from cages holding more than the normal number.", Texts.UninstallNeedsRoom.Say(false, 3));
        Assert.DoesNotContain(AllPhrases(), phrase => phrase.En.Contains("(s)"));
    }

    [Fact]
    public void Page_js_asks_only_for_words_the_plugin_sends_and_uses_every_one()
    {
        var asked = Regex.Matches(PageScriptText(), @"say\('([A-Za-z]+)'").Select(match => match.Groups[1].Value).ToHashSet();
        var sent = Texts.Page.Select(word => word.Key).Concat(Texts.PageCounts.Select(count => count.Name)).ToHashSet();

        Assert.Empty(asked.Except(sent));
        // Some keys sit in a list or a choice instead of right after say(.
        Assert.Empty(sent.Where(key => !PageScriptText().Contains($"'{key}'")));
    }

    [Fact]
    public void Page_keys_are_not_listed_twice()
    {
        var keys = Texts.Page.Select(w => w.Key).Concat(Texts.PageCounts.SelectMany(count => new[] { count.Name, count.Name + ".one" })).ToList();

        Assert.Equal(keys.Count, keys.Distinct().Count());
    }
}
