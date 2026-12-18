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

    /// <param name="Order">The sentence word by word: V the verb, O the thing, anything else a word as written.</param>
    /// <param name="WrongOrders">
    /// Ways of putting those words in an order that is certainly wrong, each a list of positions in Order. Chosen
    /// by hand: an order that only moves the thing to the front (石头我挖了), or 了 to the end, is good Chinese
    /// and must never be offered as a mistake.
    /// </param>
    private sealed record Frame(string Hanzi, string Pinyin, string English, string[] Grammar, string[] Order, int[][] WrongOrders);

    // {V} verb, {O} thing, {P} whole phrase; English: {base}, {ing}, {past} forms of the phrase.
    private static readonly Frame[] Frames =
    {
        // 我 V 了 O. Wrong: 了 before the verb, or the verb before 我.
        new("我{V}了{O}", "wǒ {V} le {O}", "I {past}", new[] { "我", "了" }, new[] { "我", "V", "了", "O" },
            new[] { new[] { 2, 0, 1, 3 }, new[] { 0, 2, 1, 3 }, new[] { 1, 0, 2, 3 }, new[] { 3, 2, 0, 1 } }),
        // 我 在 V O. Wrong: 在 before 我, 在 at the end, the verb first.
        new("我在{P}", "wǒ zài {P}", "I am {ing}", new[] { "我", "在" }, new[] { "我", "在", "V", "O" },
            new[] { new[] { 1, 0, 2, 3 }, new[] { 0, 2, 3, 1 }, new[] { 2, 0, 1, 3 }, new[] { 2, 1, 0, 3 } }),
        // 我 想 V O. Wrong: 想 after the verb. (想我VO, "wants me to", is good Chinese and is not offered.)
        new("我想{P}", "wǒ xiǎng {P}", "I want to {base}", new[] { "我", "想" }, new[] { "我", "想", "V", "O" },
            new[] { new[] { 0, 2, 1, 3 }, new[] { 0, 2, 3, 1 }, new[] { 2, 0, 1, 3 }, new[] { 2, 1, 0, 3 } }),
        // 我 不 想 V O. Wrong: 不 first, or 不 or 想 after the verb. (我想不VO means something else and is not offered.)
        new("我不想{P}", "wǒ bù xiǎng {P}", "I don't want to {base}", new[] { "我", "不", "想" }, new[] { "我", "不", "想", "V", "O" },
            new[] { new[] { 1, 0, 2, 3, 4 }, new[] { 0, 1, 3, 2, 4 }, new[] { 0, 2, 3, 1, 4 }, new[] { 0, 3, 1, 2, 4 } }),
        // 我 会 V O. Wrong: 会 at the end, or the verb or the thing before 我. (我V会O is not offered: 学会 is a real word;
        // nor 会V我O, which reads as "will V my O".)
        new("我会{P}", "wǒ huì {P}", "I know how to {base}", new[] { "我", "会" }, new[] { "我", "会", "V", "O" },
            new[] { new[] { 2, 0, 1, 3 }, new[] { 0, 2, 3, 1 }, new[] { 3, 1, 0, 2 }, new[] { 2, 1, 0, 3 } }),
        // 我 喜欢 V O. Wrong: 喜欢 after the verb, or the verb before 我.
        new("我喜欢{P}", "wǒ xǐhuan {P}", "I like {ing}", new[] { "我", "喜欢" }, new[] { "我", "喜欢", "V", "O" },
            new[] { new[] { 0, 2, 1, 3 }, new[] { 2, 0, 1, 3 }, new[] { 0, 2, 3, 1 }, new[] { 2, 1, 0, 3 } }),
        // 别 V O. Wrong: 别 after the verb, or the thing before the verb after 别. (O别V, "the stone, don't dig it", is good Chinese.)
        new("别{P}!", "bié {P}!", "Don't {base}!", new[] { "别" }, new[] { "别", "V", "O" },
            new[] { new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 0, 2, 1 }, new[] { 2, 1, 0 } }),
        // 我们 一起 V O 吧. Wrong: 吧 anywhere but the end, or 一起 after the verb.
        new("我们一起{P}吧", "wǒmen yìqǐ {P} ba", "Let's {base} together", new[] { "我们", "一起", "吧" }, new[] { "我们", "一起", "V", "O", "吧" },
            new[] { new[] { 4, 0, 1, 2, 3 }, new[] { 0, 2, 1, 3, 4 }, new[] { 0, 1, 2, 4, 3 }, new[] { 0, 4, 1, 2, 3 } }),
        // 你 想 V O 吗. Wrong: 吗 anywhere but the end, or 想 after the verb.
        new("你想{P}吗?", "nǐ xiǎng {P} ma?", "Do you want to {base}?", new[] { "你", "想", "吗" }, new[] { "你", "想", "V", "O", "吗" },
            new[] { new[] { 4, 0, 1, 2, 3 }, new[] { 0, 2, 1, 3, 4 }, new[] { 0, 1, 2, 4, 3 }, new[] { 0, 4, 1, 2, 3 } }),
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

    /// <summary>What separates the words when an order is shown as an answer.</summary>
    public const string WordGap = "  ";

    /// <summary>The sentence word by word in the right order, or null when it cannot be built.</summary>
    public static IReadOnlyList<string>? WordsInOrder(Phrase phrase, int frame)
    {
        if (frame < 0 || frame >= Frames.Length || !CanMake(phrase))
            return null;
        var words = new List<string>();
        foreach (string part in Frames[frame].Order)
            words.Add(part == "V" ? phrase.Verb.Hanzi : part == "O" ? phrase.Object.Hanzi : part);
        return words;
    }

    /// <summary>The right order as it is shown among the answers: 我  挖  了  石头.</summary>
    public static string? RightOrder(Phrase phrase, int frame) =>
        WordsInOrder(phrase, frame) is { } words ? string.Join(WordGap, words) : null;

    /// <summary>The same words in orders that are certainly wrong, shown the same way.</summary>
    public static List<string> WrongOrders(Phrase phrase, int frame)
    {
        var result = new List<string>();
        if (WordsInOrder(phrase, frame) is not { } words)
            return result;
        string right = string.Join(WordGap, words);
        foreach (int[] order in Frames[frame].WrongOrders)
        {
            // When the verb and the thing are written the same, two orders can read the same; such a one is left out.
            string text = string.Join(WordGap, System.Linq.Enumerable.Select(order, i => words[i]));
            if (text != right && !result.Contains(text))
                result.Add(text);
        }
        return result;
    }

    private static string FirstWord(string english, out string rest)
    {
        int space = english.IndexOf(' ');
        rest = space < 0 ? "" : english.Substring(space);
        return space < 0 ? english : english.Substring(0, space);
    }
}
