using System;
using System.Collections.Generic;

namespace ChineseTerraria.Core;

/// <summary>A full sentence built around a phrase.</summary>
public sealed record Sentence(string Hanzi, string Pinyin, string English, IReadOnlyList<string> GrammarWords);

/// <summary>
/// Sentence patterns that turn "verb + thing" phrases into full sentences, to teach a little grammar.
/// The order is fixed: a pattern's position is sent between players, so only ever add to the end.
/// </summary>
public static class Sentences
{
    /// <summary>The pattern for something that was just done: 我挖了石头, "I mined stone".</summary>
    public const int Past = 0;

    private sealed record Frame(string Hanzi, string Pinyin, string English, string[] Grammar);

    // {V} verb, {O} thing, {P} whole phrase; English: {base}, {ing}, {past} forms of the phrase.
    private static readonly Frame[] Frames =
    {
        new("我{V}了{O}", "wǒ {V} le {O}", "I {past}", new[] { "我", "了" }),
        new("我在{P}", "wǒ zài {P}", "I am {ing}", new[] { "我", "在" }),
        new("我想{P}", "wǒ xiǎng {P}", "I want to {base}", new[] { "我", "想" }),
        new("我不想{P}", "wǒ bù xiǎng {P}", "I don't want to {base}", new[] { "我", "不", "想" }),
        new("我会{P}", "wǒ huì {P}", "I know how to {base}", new[] { "我", "会" }),
        new("我喜欢{P}", "wǒ xǐhuan {P}", "I like {ing}", new[] { "我", "喜欢" }),
        new("别{P}!", "bié {P}!", "Don't {base}!", new[] { "别" }),
        new("我们一起{P}吧", "wǒmen yīqǐ {P} ba", "Let's {base} together", new[] { "我们", "一起", "吧" }),
        new("你想{P}吗?", "nǐ xiǎng {P} ma?", "Do you want to {base}?", new[] { "你", "想", "吗" }),
    };

    public static int Count => Frames.Length;

    // The English verbs the phrase list starts its meanings with: base form, -ing form, past form.
    private static readonly Dictionary<string, (string Ing, string Past)> Verbs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["mine"] = ("mining", "mined"), ["dig"] = ("digging", "dug"), ["chop"] = ("chopping", "chopped"),
        ["break"] = ("breaking", "broke"), ["clear"] = ("clearing", "cleared"), ["smash"] = ("smashing", "smashed"),
        ["cut"] = ("cutting", "cut"), ["pick"] = ("picking", "picked"), ["place"] = ("placing", "placed"),
        ["put"] = ("putting", "put"), ["build"] = ("building", "built"), ["light"] = ("lighting", "lit"),
        ["hang"] = ("hanging", "hung"), ["lay"] = ("laying", "laid"), ["plant"] = ("planting", "planted"),
        ["install"] = ("installing", "installed"), ["make"] = ("making", "made"), ["smelt"] = ("smelting", "smelted"),
        ["weave"] = ("weaving", "wove"), ["cook"] = ("cooking", "cooked"), ["brew"] = ("brewing", "brewed"),
        ["gather"] = ("gathering", "gathered"), ["kill"] = ("killing", "killed"), ["defeat"] = ("defeating", "defeated"),
        ["ask"] = ("asking", "asked"), ["pet"] = ("petting", "petted"), ["enter"] = ("entering", "entered"),
        ["catch"] = ("catching", "caught"), ["drink"] = ("drinking", "drank"), ["eat"] = ("eating", "ate"),
        ["use"] = ("using", "used"), ["throw"] = ("throwing", "threw"), ["buy"] = ("buying", "bought"),
        ["sell"] = ("selling", "sold"), ["wear"] = ("wearing", "wore"), ["ride"] = ("riding", "rode"),
    };

    /// <summary>Whether sentences can be built from this phrase.</summary>
    public static bool CanMake(Phrase phrase) => phrase.HasVerbAndObject && Verbs.ContainsKey(FirstWord(phrase.English, out _));

    /// <summary>Builds the sentence for a pattern, or null when the phrase or the pattern does not allow it.</summary>
    public static Sentence? Make(Phrase phrase, int frame)
    {
        if (frame < 0 || frame >= Frames.Length || !CanMake(phrase))
            return null;
        Frame f = Frames[frame];
        string verb = FirstWord(phrase.English, out string rest);
        (string ing, string past) = Verbs[verb];

        string hanzi = f.Hanzi.Replace("{V}", phrase.Verb.Hanzi).Replace("{O}", phrase.Object.Hanzi).Replace("{P}", phrase.Hanzi);
        string pinyin = f.Pinyin.Replace("{V}", phrase.Verb.Pinyin).Replace("{O}", phrase.Object.Pinyin).Replace("{P}", phrase.Pinyin);
        string english = f.English.Replace("{base}", verb + rest).Replace("{ing}", ing + rest).Replace("{past}", past + rest);
        return new Sentence(hanzi, pinyin, english, f.Grammar);
    }

    private static string FirstWord(string english, out string rest)
    {
        int space = english.IndexOf(' ');
        rest = space < 0 ? "" : english.Substring(space);
        return space < 0 ? english : english.Substring(0, space);
    }
}
