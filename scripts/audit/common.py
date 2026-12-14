"""Shared helpers for the audit scripts."""
import collections
import os
import re
import unicodedata

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DATA = os.path.join(ROOT, "ChineseTerraria", "Data")
SOUNDS = os.path.join(ROOT, "ChineseTerraria", "Sounds")
OVERRIDES = os.path.join(ROOT, "scripts", "voice", "pronunciation-overrides.txt")
MARK = {"̄": 1, "́": 2, "̌": 3, "̀": 4}


def rows(name):
    for line in open(os.path.join(DATA, name), encoding="utf-8"):
        line = line.rstrip("\n")
        if line.strip() and not line.lstrip().startswith("#"):
            yield [field.strip() for field in line.split("\t")]


def is_han(c):
    return "一" <= c <= "鿿"


def num(syllable):
    """A tone-marked syllable as ("shi", 2). Neutral tone is 5 and ü is written v."""
    tone, out = 5, ""
    for ch in unicodedata.normalize("NFD", syllable.lower()):
        if ch in MARK:
            tone = MARK[ch]
        elif ch == "̈":
            out = out[:-1] + "v"
        else:
            out += ch
    return out, tone


INITIAL = r"(?:zh|ch|sh|[bpmfdtnlgkhjqxrzcsyw])?"
FINAL = (r"(?:iang|iong|uang|ueng|ang|eng|ing|ong|uai|ian|iao|uan|van|ai|ei|ao|ou|an|en|er|ia|ie|iu|in|ua|uo|ui|un"
         r"|ue|ve|vn|a|o|e|i|u|v)")


def syllables(pinyin):
    """Running pinyin ("nǐ hǎo ma?") as [("ni", 3), ("hao", 3), ("ma", 5)]."""
    result = []
    text = re.sub(r"[^\w' ]", "", pinyin.lower(), flags=re.U).replace("nǎr", "nǎ er")
    for word in re.split(r"[ ']", text):
        if not word:
            continue
        plain, tones = "", {}
        for ch in unicodedata.normalize("NFD", word):
            if ch in MARK:
                tones[len(plain) - 1] = MARK[ch]
            elif ch == "̈":
                plain = plain[:-1] + "v"
            else:
                plain += ch
        pos = 0
        while pos < len(plain):
            m = re.match(INITIAL + FINAL, plain[pos:])
            if not m:
                raise ValueError("cannot split " + pinyin)
            end = pos + m.end()
            # do not take the next syllable's first letter: "fāngàn" is fāng-àn only if what follows is a vowel
            while end < len(plain) and plain[end] in "aeiouv" and plain[end - 1] in "ng" and end - pos > 1:
                end -= 1
            tone = next((tones[i] for i in range(pos, end) if i in tones), 5)
            result.append((plain[pos:end], tone))
            pos = end
    return result


def word_syllables():
    """{word: [(syllable, tone)]} from words.tsv."""
    return {w[0]: [num(s) for s in w[2].split()] for w in rows("words.tsv")}


def expected(hanzi, words):
    """The syllables of a text made of words from the word list, or None."""
    longest = max(map(len, words))
    out, i = [], 0
    while i < len(hanzi):
        for n in range(min(longest, len(hanzi) - i), 0, -1):
            if hanzi[i:i + n] in words:
                out += words[hanzi[i:i + n]]
                i += n
                break
        else:
            return None
    return out


def spoken_lines():
    """Everything that has a recording: [(folder, file name, Chinese, [(syllable, tone)])]."""
    import sys
    sys.path.insert(0, os.path.join(ROOT, "scripts", "voice"))
    import generate
    words = word_syllables()
    pinyin_of = {}
    for g in rows("greetings.tsv"):
        pinyin_of["g_" + g[0]] = g[3]
    for d in rows("dialogues.tsv"):
        pinyin_of[("a_" if d[0] == "ask" else "r_") + d[1]] = d[3]
    out = []
    for folder, wanted in generate.wanted_clips().items():
        for name, hanzi in wanted.items():
            han = "".join(c for c in hanzi if is_han(c))
            mine = syllables(pinyin_of[name]) if name in pinyin_of else expected(han, words)
            if han.endswith("哪儿"):
                mine = mine[:-2] + [("nar", 3)]
            out.append((folder, name, hanzi, mine))
    return out
