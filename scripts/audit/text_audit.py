#!/usr/bin/env python3
"""Check every word and line of Chinese in the mod against open-source references.

    pip install pycccedict opencc-python-reimplemented pypinyin
    python3 scripts/audit/text_audit.py [path/to/kokoro-multi-lang-v1_1]

1. Simplified characters only (OpenCC).
2. Each word's pinyin against CC-CEDICT; for words CC-CEDICT does not have, each character's reading.
3. Each word's English against CC-CEDICT's definitions (lists words with nothing in common, to read by hand).
4. Counter words against CC-CEDICT's "CL:" notes.
5. All pinyin against pypinyin, a second source.
6. With the voice model's folder: how the voice engine will read each line (its dictionary plus
   scripts/voice/pronunciation-overrides.txt) against our pinyin. A difference here means the recording says
   something other than what is written.

Everything it prints needs a human decision: a difference is not always a mistake (see docs/audit).
"""
import collections
import re
import sys

from common import OVERRIDES, expected, is_han, num, rows, spoken_lines, syllables, word_syllables

from pycccedict.cccedict import CcCedict
import opencc
from pypinyin import Style, lazy_pinyin

CE = collections.defaultdict(list)
for entry in CcCedict().get_entries():
    CE[entry["simplified"]].append(entry)


def readings(hanzi):
    out = []
    for entry in CE.get(hanzi, []):
        syl = []
        for s in entry["pinyin"].lower().split():
            m = re.match(r"^([a-zü:]+)([1-5])$", s)
            if not m:
                syl = None
                break
            syl.append((m.group(1).replace("u:", "v").replace("ü", "v"), int(m.group(2))))
        if syl:
            out.append(syl)
    return out


def char_readings(c):
    return {r[0] for r in readings(c) if len(r) == 1}


def show(syl):
    return " ".join(a + str(t) for a, t in syl)


words = list(rows("words.tsv"))
lines = ([w[0] for w in words] + [p[2] for p in rows("phrases.tsv")] + [g[2] for g in rows("greetings.tsv")]
         + [d[2] for d in rows("dialogues.tsv")])

print("== 1. characters that are not Simplified ==")
t2s = opencc.OpenCC("t2s")
for text in lines:
    if t2s.convert(text) != text:
        print("  ", text, "->", t2s.convert(text))

print("== 2. word pinyin against CC-CEDICT ==")
count = collections.Counter()
for w in words:
    hanzi, mine = w[0], [num(s) for s in w[2].split()]
    found = readings(hanzi)
    if found:
        if mine in found:
            count["same"] += 1
        elif any(len(r) == len(mine) and all(a == b and (t == u or 5 in (t, u)) for (a, t), (b, u) in zip(mine, r))
                 for r in found):
            count["neutral tone differs"] += 1
            print("   neutral:", hanzi, w[2], "| CC-CEDICT:", "; ".join(map(show, found)))
        else:
            count["different"] += 1
            print("   DIFFERENT:", hanzi, w[2], "| CC-CEDICT:", "; ".join(map(show, found)))
    else:
        bad = [(c, m) for c, m in zip(hanzi, mine)
               if m not in char_readings(c) and not (m[1] == 5 and any(a == m[0] for a, _ in char_readings(c)))]
        count["not in CC-CEDICT, a character's reading unknown" if bad else "not in CC-CEDICT, every character's reading known"] += 1
        if bad:
            print("   character:", hanzi, w[2], bad)
print("  ", dict(count))

print("== 3. word English with nothing in common with CC-CEDICT's definitions ==")
STOP = set("a an the to of or and for in on with be is one as its etc sb sth".split())


def tokens(text):
    return {re.sub(r"(es|s|ing|ed)$", "", t) for t in re.findall(r"[a-z]+", text.lower())} - STOP


for w in words:
    if w[0] in CE:
        defs = " ; ".join(d for e in CE[w[0]] for d in e["definitions"])
        if not tokens(w[3]) & tokens(defs):
            print("  ", w[0], w[1], "|", w[3], "| CC-CEDICT:", defs[:100])

print("== 4. counter words CC-CEDICT does not list for the word ==")
for w in words:
    if len(w) > 5 and w[5]:
        listed = set()
        for e in CE.get(w[0], []):
            for d in e["definitions"]:
                if d.startswith("CL:"):
                    listed |= {c for part in d[3:].split(",") for c in part.split("[")[0].split("|")[-1]}
        if listed and w[5] not in listed:
            print("  ", w[0], w[3], "| ours", w[5], "| CC-CEDICT", "".join(sorted(listed)))

print("== 5. pinyin against pypinyin (differences beyond neutral tones, 一 and 不) ==")
for source, h, p in (("phrases.tsv", 2, 3), ("greetings.tsv", 2, 3), ("dialogues.tsv", 2, 3), ("words.tsv", 0, 1)):
    for r in rows(source):
        han = "".join(c for c in r[h] if is_han(c))
        mine = syllables(r[p])
        theirs = [(re.sub(r"\d", "", s).replace("ü", "v"), int(s[-1]) if s[-1].isdigit() else 5)
                  for s in lazy_pinyin(han, style=Style.TONE3, neutral_tone_with_five=True)]
        if len(mine) != len(theirs):
            if not han.endswith("哪儿"):
                print("   length:", r[h], r[p])
            continue
        diff = [(c, m, t) for c, m, t in zip(han, mine, theirs)
                if m != t and c not in "一不" and (m[0] != t[0] or 5 not in (m[1], t[1]))]
        if diff:
            print("  ", r[h], r[p], "|", " ".join(f"{c}: ours {m[0]}{m[1]}, pypinyin {t[0]}{t[1]}" for c, m, t in diff))

if len(sys.argv) > 1:
    print("== 6. how the voice engine reads each line, against our pinyin ==")
    lexicon = {}
    for path in (sys.argv[1] + "/lexicon-zh.txt", OVERRIDES):
        seen = set()
        for line in open(path, encoding="utf-8"):
            f = line.split()
            if len(f) > 1 and f[0] not in seen:
                if path == OVERRIDES or f[0] not in lexicon:
                    lexicon[f[0]] = f[1:]
                seen.add(f[0])
    # The engine's own notation for a syllable, learned from characters with a single reading.
    notation = collections.defaultdict(collections.Counter)
    for key, f in lexicon.items():
        if len(key) == 1 and is_han(key) and f[-1].isdigit():
            single = {a for a, _ in char_readings(key)}
            if len(single) == 1:
                notation[" ".join(f[:-1])][next(iter(single))] += 1
    notation = {k: v.most_common(1)[0][0] for k, v in notation.items()}
    same = differ = 0
    for folder, name, hanzi, mine in spoken_lines():
        engine, i = [], 0
        while i < len(hanzi):   # the engine takes the longest dictionary entry at each position
            for n in range(min(13, len(hanzi) - i), 0, -1):
                if hanzi[i:i + n] in lexicon:
                    buffer = []
                    for token in lexicon[hanzi[i:i + n]]:
                        if token.isdigit():
                            engine.append((notation.get(" ".join(buffer), "?" + "".join(buffer)), int(token)))
                            buffer = []
                        else:
                            buffer.append(token)
                    i += n
                    break
            else:
                i += 1
        ok = mine is not None and len(mine) == len(engine) and all(
            m == e or (m[0] == e[0] and m[1] == 3 and e[1] == 2 and k + 1 < len(mine) and mine[k + 1][1] == 3)
            or e[0].startswith("?")
            for k, (m, e) in enumerate(zip(mine, engine)))
        same += ok
        differ += not ok
        if not ok:
            print("  ", folder, name, hanzi, "| ours", mine and show(mine), "| engine", show(engine))
    print("  ", same, "lines read as written;", differ, "differ")
