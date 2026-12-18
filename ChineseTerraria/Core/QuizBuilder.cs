using System;
using System.Collections.Generic;
using System.Linq;

namespace ChineseTerraria.Core;

/// <summary>The kinds of question. The numbers are sent between players, so only ever add to the end.</summary>
public enum QuizKind
{
    /// <summary>Chinese shown, pick the English.</summary>
    Meaning,
    /// <summary>English shown, pick the Chinese.</summary>
    Reverse,
    /// <summary>Chinese heard and not shown, pick the English.</summary>
    Listening,
    /// <summary>Characters shown, pick the pinyin with the right tones.</summary>
    Pinyin,
    /// <summary>Pick the tone of one syllable.</summary>
    Tone,
    /// <summary>A full sentence shown, pick the English.</summary>
    Sentence,
    /// <summary>Pick the counter word (measure word) that goes with a thing.</summary>
    Measure,
    /// <summary>Meaning and pinyin shown, pick the word written with the right characters among look-alikes.</summary>
    Character,
    /// <summary>
    /// The teacher says something and the player picks the reply. Always the player's own practice, never sent
    /// between players: its item is a dialogue, not something in the book.
    /// </summary>
    Dialogue,
    /// <summary>Chinese heard and not shown, pick the pinyin with the tones that were said.</summary>
    HearTones,
    /// <summary>An English sentence shown, pick the Chinese with its words in the right order.</summary>
    WordOrder,
}

/// <summary>
/// One question. Variant is the sentence pattern for a sentence question, the syllable asked about for a tone
/// question, and 0 otherwise. What the question shows is worked out from these by <see cref="QuizFacts"/>.
/// </summary>
public sealed record Quiz(QuizKind Kind, string ItemKey, int Variant, IReadOnlyList<string> Options, int CorrectIndex);

/// <summary>What a question shows on screen and what its right answer is.</summary>
public sealed record QuizFace(
    string Question, string Main, string Sub, string Answer, string? Clip,
    string RevealHanzi, string RevealPinyin, string RevealEnglish)
{
    /// <summary>The syllables of <see cref="RevealPinyin"/>, when it is a single word or phrase; null for a sentence.</summary>
    public IReadOnlyList<string>? RevealSyllables { get; init; }

    /// <summary>The words the answer is made of, for the explanation shown with the result. Empty for a single word.</summary>
    public IReadOnlyList<Word> Parts { get; init; } = System.Array.Empty<Word>();
}

/// <summary>What the player allows and has reached. Decides the kinds of question they get.</summary>
/// <param name="HasClip">Says whether a recording exists for a clip path. Null means every clip exists.</param>
/// <param name="Audit">Which recordings are fit for listening questions. Null means all of them.</param>
public sealed record QuizSettings(Rank Rank, bool Words = true, bool Sentences = true, bool CanListen = true,
    Func<string, bool>? HasClip = null, ClipAudit? Audit = null)
{
    /// <summary>There is a recording of this, and it is clear enough to be asked about by ear.</summary>
    public bool CanAskByEar(string clip, bool tones = false) =>
        CanListen && (HasClip == null || HasClip(clip))
        && (Audit == null || (tones ? Audit.TonesClear(clip) : Audit.Clear(clip)));
}

/// <summary>
/// Works out a question's text and right answer from the book alone. In multiplayer the server does this itself,
/// so a player's game cannot make up a question or claim a wrong answer was right.
/// </summary>
public static class QuizFacts
{
    public const int MinOptions = 3, MaxOptions = 4;

    public static readonly IReadOnlyList<string> ToneOptions = new[]
    {
        "1st tone: high and level (mā)",
        "2nd tone: rising (má)",
        "3rd tone: dips, then rises (mǎ)",
        "4th tone: falling (mà)",
    };

    public static QuizFace? Face(PhraseBook book, QuizKind kind, string itemKey, int variant)
    {
        QuizFace? face = Bare(book, kind, itemKey, variant);
        if (face == null)
            return null;
        ILearnItem item = book.Item(itemKey)!;
        IReadOnlyList<Word> parts = item is Phrase { Words.Count: > 1 } phrase ? phrase.Words : System.Array.Empty<Word>();
        IReadOnlyList<string>? syllables = kind is QuizKind.Sentence or QuizKind.WordOrder ? null : item.Syllables;
        if (kind == QuizKind.Measure && item is Word { Measure: { } measure } && book.WordByHanzi("一") is { } one)
        {
            // The answer shown is 一 + counter + thing, so its syllables and parts are those three words'.
            syllables = new[] { OneBefore(measure) }.Concat(measure.Syllables).Concat(item.Syllables).ToList();
            parts = new[] { one, measure, (Word)item };
        }
        return face with { RevealSyllables = syllables, Parts = parts };
    }

    private static QuizFace? Bare(PhraseBook book, QuizKind kind, string itemKey, int variant)
    {
        ILearnItem? item = book.Item(itemKey);
        if (item == null)
            return null;
        string what = item is Word ? "word" : "phrase";
        switch (kind)
        {
            case QuizKind.Meaning when variant == 0:
                return new QuizFace($"What does this {what} mean?", item.Hanzi, item.Pinyin, item.English, item.Clip,
                    item.Hanzi, item.Pinyin, item.English);
            case QuizKind.Reverse when variant == 0:
                return new QuizFace("How do you say this in Chinese?", item.English, "", item.Hanzi, null,
                    item.Hanzi, item.Pinyin, item.English);
            case QuizKind.Character when variant == 0 && item is Word && LookAlikes.Miswritten(item.Hanzi).Count >= MaxOptions - 1:
                return new QuizFace("Which one is written correctly?", item.English, item.Pinyin, item.Hanzi, item.Clip,
                    item.Hanzi, item.Pinyin, item.English);
            case QuizKind.Listening when variant == 0:
                return new QuizFace("Listen. What does it mean?", "", "", item.English, item.Clip,
                    item.Hanzi, item.Pinyin, item.English);
            case QuizKind.HearTones when variant == 0 && CanHearTones(item):
                return new QuizFace("Listen. Which tones do you hear?", "", "", item.Pinyin, item.Clip,
                    item.Hanzi, item.Pinyin, item.English);
            case QuizKind.Pinyin when variant == 0:
                return new QuizFace("Which pinyin has the right tones?", item.Hanzi, "", item.Pinyin, null,
                    item.Hanzi, item.Pinyin, item.English);
            case QuizKind.Tone when variant >= 0 && variant < item.Syllables.Count:
            {
                int tone = Pinyin.Tone(item.Syllables[variant]);
                if (tone == 0)
                    return null;
                string[] plain = item.Syllables.Select(Pinyin.Plain).ToArray();
                string sub = Pinyin.Replace(item.Pinyin, item.Syllables, plain) ?? string.Join(" ", plain);
                string question = item.Hanzi.Length == 1
                    ? $"Which tone does {item.Hanzi} ({plain[variant]}) have?"
                    : $"Which tone does {item.Hanzi[variant]} ({plain[variant]}) have here?";
                return new QuizFace(question, item.Hanzi, sub, ToneOptions[tone - 1], null, item.Hanzi, item.Pinyin, item.English);
            }
            case QuizKind.Measure when variant == 0 && item is Word { Measure: { } measure } thing && book.WordByHanzi("一") is { } one:
                return new QuizFace($"Which counter word goes with {thing.Hanzi} ({thing.English})?", $"一 ? {thing.Hanzi}",
                    $"{one.Pinyin} ? {thing.Pinyin}", MeasureOption(measure), null,
                    one.Hanzi + measure.Hanzi + thing.Hanzi, $"{OneBefore(measure)} {measure.Pinyin} {thing.Pinyin}", $"one {thing.English}");
            case QuizKind.Sentence when item is Phrase phrase:
            {
                Sentence? s = Sentences.Make(phrase, variant);
                if (s == null)
                    return null;
                string? clip = variant == Sentences.Past ? "Sentences/" + phrase.ClipName : null;
                return new QuizFace("What does this sentence mean?", s.Hanzi, s.Pinyin, s.English, clip, s.Hanzi, s.Pinyin, s.English);
            }
            case QuizKind.WordOrder when item is Phrase phrase:
            {
                Sentence? s = Sentences.Make(phrase, variant);
                string? order = Sentences.RightOrder(phrase, variant);
                if (s == null || order == null)
                    return null;
                return new QuizFace("Which is the right word order?", s.English, "", order, null, s.Hanzi, s.Pinyin, s.English);
            }
            default:
                return null;
        }
    }

    /// <summary>
    /// Whether the tones written for this item are the tones a speaker says, so that it can be asked by ear.
    /// Left out: 一 and 不, which change tone with what follows; two third tones in a row, where the first is said
    /// as a second tone; ü, which some fonts cannot draw with tone marks; single syllables, where the voice is least dependable; and anything too
    /// long to hold in the ear.
    /// </summary>
    public static bool CanHearTones(ILearnItem item)
    {
        IReadOnlyList<string> syllables = item.Syllables;
        if (syllables.Count < 2 || syllables.Count > 4 || syllables.All(s => Pinyin.Tone(s) == 0))
            return false;
        if (item.Hanzi.Contains('一') || item.Hanzi.Contains('不'))
            return false;
        if (syllables.Any(s => s.Contains('ü') || Pinyin.Plain(s).Contains('ü')))
            return false;
        for (int i = 1; i < syllables.Count; i++)
        {
            if (Pinyin.Tone(syllables[i - 1]) == 3 && Pinyin.Tone(syllables[i]) == 3)
                return false;
        }
        return true;
    }

    /// <summary>Counters whose uses overlap, so one is never the "wrong" answer when another is right.</summary>
    private static readonly string[] OverlappingCounters =
    {
        "根支条把", "只条匹", "颗块枚片", "件顶双副", "张面片块", "盏台支", "棵根朵", "瓶碗", "辆台", "本张",
    };

    public static bool CountersOverlap(string a, string b) =>
        OverlappingCounters.Any(set => set.Contains(a) && set.Contains(b));

    /// <summary>
    /// 一 as it is said before a counter word: yí before a fourth tone (and before 个), yì before the others.
    /// </summary>
    public static string OneBefore(Word measure)
    {
        int next = measure.Syllables.Count > 0 ? Pinyin.Tone(measure.Syllables[0]) : 0;
        return next == 4 || next == 0 ? "yí" : "yì";
    }

    /// <summary>How a counter word is written as a choice: 块 kuài.</summary>
    public static string MeasureOption(Word measure) => $"{measure.Hanzi}  {measure.Pinyin}";

    /// <summary>
    /// Checks a question that came from somewhere else. Returns the position of the right answer,
    /// or -1 when the question is not one this book could have asked.
    /// </summary>
    public static int Check(PhraseBook book, QuizKind kind, string itemKey, int variant, IReadOnlyList<string> options)
    {
        QuizFace? face = Face(book, kind, itemKey, variant);
        if (face == null || options.Count < MinOptions || options.Count > MaxOptions)
            return -1;
        if (options.Any(string.IsNullOrWhiteSpace) || options.Distinct(StringComparer.Ordinal).Count() != options.Count)
            return -1;
        // The game's text drawing treats [..] as colour and icon codes. Nothing in the book uses these characters,
        // so an option that does was not built from it.
        if (options.Any(o => o.Any(c => c == '[' || c == ']' || c == '\\' || char.IsControl(c))))
            return -1;
        if (kind == QuizKind.Tone && !options.SequenceEqual(ToneOptions))
            return -1;
        int index = -1;
        for (int i = 0; i < options.Count; i++)
        {
            if (options[i] == face.Answer)
                index = i;
        }
        return index;
    }
}

public static class QuizBuilder
{
    /// <summary>A character needs to have met this many things before the teacher asks anything.</summary>
    public const int MinSeen = 3;

    /// <summary>Builds the next question for this learner, or null when that is not possible yet.</summary>
    public static Quiz? Build(PhraseBook book, Progress progress, QuizSettings settings, Random rng)
    {
        bool Eligible(string key) => book.Item(key) is { } item && (settings.Words || item is Phrase);

        if (progress.SeenKeys.Count(Eligible) < MinSeen)
            return null;
        string? key = progress.Next(Eligible, rng);
        return key == null ? null : BuildAbout(book, progress, settings, rng, key);
    }

    /// <summary>Builds a question about one particular item, or null when the book has no such item.</summary>
    public static Quiz? BuildAbout(PhraseBook book, Progress progress, QuizSettings settings, Random rng, string key)
    {
        if (book.Item(key) is not { } asked)
            return null;

        List<QuizKind> kinds = KindsFor(asked, progress, settings);
        // Try the kinds in a random order; a kind can fail when the book is too small to offer wrong answers.
        while (kinds.Count > 0)
        {
            int pick = rng.Next(kinds.Count);
            QuizKind kind = kinds[pick];
            kinds.RemoveAt(pick);
            Quiz? quiz = Make(book, asked, kind, settings, rng);
            if (quiz != null)
                return quiz;
        }
        return null;
    }

    /// <summary>The kinds of question this learner can get about this item. Harder kinds open up with rank.</summary>
    public static List<QuizKind> KindsFor(ILearnItem item, Progress progress, QuizSettings settings)
    {
        var kinds = new List<QuizKind> { QuizKind.Meaning };
        int box = progress.Box(item.Key);
        if (settings.Rank >= Rank.Apprentice)
        {
            kinds.Add(QuizKind.Reverse);
            if (settings.CanAskByEar(item.Clip))
                kinds.Add(QuizKind.Listening);
            if (box >= 1 && item is Word { Measure: not null })
                kinds.Add(QuizKind.Measure);
        }
        // The harder kinds only for something already answered right at least once.
        if (settings.Rank >= Rank.Scholar && box >= 1)
        {
            // Not for ü: some fonts cannot draw its tone marks, and the choices would look the same.
            if (!item.Syllables.Any(s => s.Contains('ü') || Pinyin.Plain(s).Contains('ü')))
                kinds.Add(QuizKind.Pinyin);
            if (item.Syllables.Any(s => Pinyin.Tone(s) != 0))
                kinds.Add(QuizKind.Tone);
            if (QuizFacts.CanHearTones(item) && settings.CanAskByEar(item.Clip, tones: true))
                kinds.Add(QuizKind.HearTones);
            if (item is Word && LookAlikes.Miswritten(item.Hanzi).Count >= QuizFacts.MaxOptions - 1)
                kinds.Add(QuizKind.Character);
        }
        if (settings.Rank >= Rank.Scholar && settings.Sentences && box >= 1 && item is Phrase phrase && Sentences.CanMake(phrase))
        {
            // Twice, so that sentences come up as often as the two tone kinds together.
            kinds.Add(QuizKind.Sentence);
            kinds.Add(QuizKind.Sentence);
            kinds.Add(QuizKind.WordOrder);
        }
        return kinds;
    }

    private static Quiz? Make(PhraseBook book, ILearnItem asked, QuizKind kind, QuizSettings settings, Random rng)
    {
        int count = settings.Rank >= Rank.Apprentice ? QuizFacts.MaxOptions : QuizFacts.MinOptions;
        int variant = 0;
        List<string> wrong;
        switch (kind)
        {
            case QuizKind.Meaning:
            case QuizKind.Listening:
                wrong = Pick(Similar(book, asked, rng).Select(i => i.English), asked.English, count - 1);
                break;
            case QuizKind.Reverse:
                wrong = Pick(Similar(book, asked, rng).Select(i => i.Hanzi), asked.Hanzi, count - 1);
                break;
            case QuizKind.Pinyin:
                wrong = Pick(ToneMixUps(asked, rng), asked.Pinyin, count - 1);
                break;
            case QuizKind.HearTones:
                wrong = Pick(OneToneOff(asked, rng), asked.Pinyin, count - 1);
                break;
            case QuizKind.Character:
            {
                List<string> miswritten = LookAlikes.Miswritten(asked.Hanzi);
                Shuffle(miswritten, rng);
                wrong = Pick(miswritten, asked.Hanzi, count - 1);
                break;
            }
            case QuizKind.Measure:
            {
                if (asked is not Word { Measure: { } measure })
                    return null;
                // 个 can stand in for most counters in everyday speech, so it is never offered as a wrong answer.
                // Nor is a counter that could reasonably be used for the same kind of thing.
                List<Word> others = book.Words.Where(w => w.Group == "measure" && w != measure && w.Hanzi != "个"
                    && !QuizFacts.CountersOverlap(measure.Hanzi, w.Hanzi)).ToList();
                Shuffle(others, rng);
                wrong = Pick(others.Select(QuizFacts.MeasureOption), QuizFacts.MeasureOption(measure), count - 1);
                break;
            }
            case QuizKind.Tone:
            {
                List<int> toned = Enumerable.Range(0, asked.Syllables.Count).Where(i => Pinyin.Tone(asked.Syllables[i]) != 0).ToList();
                if (toned.Count == 0)
                    return null;
                variant = toned[rng.Next(toned.Count)];
                int answer = Pinyin.Tone(asked.Syllables[variant]) - 1;
                return new Quiz(kind, asked.Key, variant, QuizFacts.ToneOptions, answer);
            }
            case QuizKind.Sentence:
            {
                if (asked is not Phrase phrase)
                    return null;
                variant = rng.Next(Sentences.Count);
                Sentence? right = Sentences.Make(phrase, variant);
                if (right == null)
                    return null;
                // Wrong answers: the same phrase in other patterns (tests the grammar)
                // and other phrases in the same pattern (tests the words).
                var candidates = new List<string>();
                List<int> frames = Enumerable.Range(0, Sentences.Count).Where(f => f != variant).ToList();
                Shuffle(frames, rng);
                candidates.AddRange(frames.Take(2).Select(f => Sentences.Make(phrase, f)!.English));
                foreach (ILearnItem other in Similar(book, asked, rng))
                {
                    if (other is Phrase p && Sentences.Make(p, variant) is { } s)
                        candidates.Add(s.English);
                    if (candidates.Count >= 6)
                        break;
                }
                wrong = Pick(candidates, right.English, count - 1);
                break;
            }
            case QuizKind.WordOrder:
            {
                if (asked is not Phrase phrase)
                    return null;
                variant = rng.Next(Sentences.Count);
                if (Sentences.RightOrder(phrase, variant) is not { } rightOrder)
                    return null;
                List<string> orders = Sentences.WrongOrders(phrase, variant);
                Shuffle(orders, rng);
                wrong = Pick(orders, rightOrder, count - 1);
                break;
            }
            default:
                return null;
        }
        if (wrong.Count < QuizFacts.MinOptions - 1)
            return null;

        QuizFace? face = QuizFacts.Face(book, kind, asked.Key, variant);
        if (face == null)
            return null;
        var options = new List<string>(wrong);
        int correctIndex = rng.Next(options.Count + 1);
        options.Insert(correctIndex, face.Answer);
        return new Quiz(kind, asked.Key, variant, options, correctIndex);
    }

    /// <summary>
    /// Other items of the same sort with a different meaning: the ones from the same group first
    /// (verbs for a verb, monsters for a monster), each part in a random order.
    /// </summary>
    private static IEnumerable<ILearnItem> Similar(PhraseBook book, ILearnItem asked, Random rng)
    {
        IEnumerable<ILearnItem> pool = asked is Word ? book.Words : book.All;
        var same = new List<ILearnItem>();
        var rest = new List<ILearnItem>();
        foreach (ILearnItem item in pool)
        {
            if (item.Key != asked.Key && !string.Equals(item.English, asked.English, StringComparison.OrdinalIgnoreCase))
                (item.Group == asked.Group ? same : rest).Add(item);
        }
        Shuffle(same, rng);
        Shuffle(rest, rng);
        return same.Concat(rest);
    }

    /// <summary>The same pinyin with the tones of one or two syllables changed.</summary>
    /// <summary>
    /// Every way of getting exactly one tone wrong, in a random order. Neutral syllables are left alone:
    /// by ear, a light syllable is not a fair trap.
    /// </summary>
    private static List<string> OneToneOff(ILearnItem item, Random rng)
    {
        var results = new List<string>();
        for (int at = 0; at < item.Syllables.Count; at++)
        {
            int old = Pinyin.Tone(item.Syllables[at]);
            if (old == 0)
                continue;
            for (int tone = 1; tone <= 4; tone++)
            {
                if (tone == old)
                    continue;
                string[] changed = item.Syllables.ToArray();
                changed[at] = Pinyin.WithTone(item.Syllables[at], tone);
                if (Pinyin.Replace(item.Pinyin, item.Syllables, changed) is { } text)
                    results.Add(text);
            }
        }
        Shuffle(results, rng);
        return results;
    }

    private static IEnumerable<string> ToneMixUps(ILearnItem item, Random rng)
    {
        var results = new List<string>();
        for (int attempt = 0; attempt < 40 && results.Count < 8; attempt++)
        {
            string[] changed = item.Syllables.ToArray();
            int changes = changed.Length > 1 && rng.Next(3) == 0 ? 2 : 1;
            for (int c = 0; c < changes; c++)
            {
                int at = rng.Next(changed.Length);
                int old = Pinyin.Tone(item.Syllables[at]);
                int tone = 1 + rng.Next(4);
                if (tone == old)
                    tone = tone % 4 + 1;
                changed[at] = Pinyin.WithTone(item.Syllables[at], tone);
            }
            string? text = Pinyin.Replace(item.Pinyin, item.Syllables, changed);
            if (text != null && !results.Contains(text))
                results.Add(text);
        }
        return results;
    }

    /// <summary>Takes the first <paramref name="count"/> different texts that are not the right answer.</summary>
    private static List<string> Pick(IEnumerable<string> candidates, string answer, int count)
    {
        return candidates
            .Where(c => !string.Equals(c, answer, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(count)
            .ToList();
    }

    private static void Shuffle<T>(List<T> list, Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
