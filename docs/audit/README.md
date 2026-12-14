# Audit of the Chinese and of the recordings (version 0.9.1)

A machine audit of everything the mod teaches: 528 words, 512 phrases, the sentence patterns, the teacher's
10 greetings and 43 conversation lines, and all 1,597 recordings. No person listened to anything and no native
speaker read anything; this is what open-source references and speech recognisers can tell us, and where they
cannot, it says so.

To run it again: `scripts/audit/text_audit.py` and `scripts/audit/audio_audit.py` (setup at the top of each).

## What it was checked against

| Reference | Licence | Used for |
|---|---|---|
| CC-CEDICT (through the `pycccedict` package) | CC BY-SA 4.0 | pinyin, meanings and counter words of every word |
| pypinyin | MIT | a second source for all pinyin |
| OpenCC (`opencc-python-reimplemented`) | Apache 2.0 | Simplified characters only |
| The game's own Simplified Chinese text (inside your tModLoader install; not copied into this repository) | the game's | the official name of each item and enemy |
| The voice engine's pronunciation dictionary (Kokoro v1.1, in sherpa-onnx) | Apache 2.0 | what the voice was actually told to say |
| SenseVoice, Paraformer-zh-small (speech recognisers, in sherpa-onnx) | model licences as published by their authors | what the recordings sound like, in characters |
| Zipformer keyword-spotting model, WenetSpeech (in sherpa-onnx) | Apache 2.0 | the same, in pinyin **with tones** |
| Praat (through `praat-parselmouth`) | GPL 3 | pitch of single-syllable recordings |

The references were only read. Nothing from them is included in the mod.

## The text

### Results

- **Characters.** All Simplified. The one exception is deliberate: 鮟鱇鱼 (angler fish). Its Simplified forms
  (𩽾𩾌) are in almost no font, and mainland text normally writes 鮟鱇.
- **Pinyin of the 528 words against CC-CEDICT.** 320 are in the dictionary with exactly our reading. 199 are
  compounds it does not list (铜头盔, 史莱姆王), built from characters whose readings it confirms. The rest:

  | Word | Ours | CC-CEDICT | Decision |
  |---|---|---|---|
  | 橡子 acorn | xiàngzi | xiàngzǐ | **changed** to xiàngzǐ |
  | 藤蔓 vine | téngwàn | téngmàn | kept: mainland dictionaries give wàn for a plant's runner; màn is the Taiwan reading |
  | 拉杆 lever | lāgǎn | lāgān | kept: 杆 is gǎn for a rod or handle, gān for a pole |
  | 妖精, 灯笼, 樱桃 | neutral last syllable | full tone | kept: the neutral tone is the standard mainland reading |
  | 一起, 一颗心 | yìqǐ, yì kē xīn | yī | see "一 and 不" below |

- **Pinyin against pypinyin.** Twelve differences, all places where pypinyin picks the wrong reading of a
  character with several (种 zhòng "to plant", 长凳 cháng, 花岗岩 gāng, 只 zhī as a counter, 铺 pū). Ours stand.
- **Meanings against CC-CEDICT.** 34 words share no word with the dictionary's definitions. Read one by one,
  33 are the same thing said differently or a game name (啤酒 "ale", 太阳花 "daybloom"). One was misleading and
  is **changed**: 黑寡妇蜘蛛 was glossed "black recluse" (the game's name for the enemy) but means "black widow
  spider".
- **Counter words against CC-CEDICT.** Six differences. 沙子 sand is **changed** from 块 to 把 (一块沙子 is
  not said). The other five are both acceptable (一支火把 / 一把火把, 一块皮革 / 一张皮革), and the counter
  question already never offers one of such a pair as the wrong answer.
- **Against the game's own Chinese.** Of the 440 phrases about a game item, block or creature, 268 use exactly
  the game's Simplified Chinese name and 68 a shorter or longer form of it. 104 differ on purpose: the everyday
  word where the game has a game term or a transliteration (石头 for 石块, 兔子 for 兔兔, 营火 for 篝火,
  鹰身女妖 for 鸟妖); a handful of the 104 are only the comparison matching an unrelated game name. None was
  found to be wrong Chinese.
- **All 512 phrases, the greetings, the conversations and the sentence patterns** were read through once more
  by the author of this audit (an AI, not a native speaker). One English gloss **changed**: 血月升起了 is "the
  blood moon has risen", not "is rising".

### 一 and 不

The audit found the mod inconsistent here: conversations wrote these two with the tone they are said with
(bú kèqi, yìqǐ), while the word list, a sentence pattern and counted phrases wrote the dictionary tone (yīqǐ).
Now it is one rule everywhere: inside a word or phrase they are written as spoken (yí before a fourth tone, yì
before the others; bú before a fourth tone), and on their own they are yī and bù. **Changed:** 一起, 一颗心,
the pattern 我们一起…吧, counted phrases (yìbǎi, yìqiān) and the counter question's answer (yí kuài shítou).
A test now enforces the rule.

### Not verifiable by machine

Whether a phrase is what a Mandarin speaker would naturally say. The verb choices (凿冰, 砌砖, 生营火) follow
dictionary usage, but only a native speaker can confirm them.

## The recordings

### 1. What the voice was told to say

The voice engine looks each line up in its own pronunciation dictionary. Its reading of all 1,597 lines was
compared with our pinyin, syllable by syllable. **19 words were being read with a different tone than written**,
mostly words whose second syllable is neutral, which the engine read character by character with full tones:

东西 (said dōngxī, "east and west", instead of dōngxi, "thing"), 谢谢, 喜欢, 学生, 明白, 妈妈, 葡萄, 樱桃, 寡妇,
早上, 晚上, 骨头 (gútou for gǔtou), 墓地, 个, 橡子, 一颗心, 不累, 早上好, 晚上好.

All are **fixed** in `scripts/voice/pronunciation-overrides.txt` and the 47 recordings containing them were made
again. The engine now reads every line as written.

### 2. What the recordings sound like

Every recording was played to three recognisers. "Heard right" below means at least two of the three returned
exactly the written syllables; "tones confirmed" means the tone recogniser also returned the written tones
(allowing the normal change of a third tone before another third tone).

| Recordings | Count | Heard right | Tones confirmed |
|---|---|---|---|
| Sentences | 504 | 98% | 82% |
| Conversations and greetings | 53 | 94% | 79% |
| Phrases | 512 | 96% | 51% |
| Words of three or more syllables | 197 | 92% | 53% |
| Words of two syllables | 214 | 76% | 47% |
| Words of one syllable | 117 | **25%** | **21%** |

Two things stand out.

**Short single words are poor.** For a one-syllable word the recognisers typically hear an extra sound before
or after it (水 as "shuài yǐng", 十 as "zhíjiē tā", 金币 as "jīnbì ya") and a falling tone whatever the written
tone. To find out whether that is the recognisers or the recordings, the same 19 short words were spoken by a
different open-source voice and judged the same way: all 19 were heard right by that voice, none by ours. So it
is the recordings. More speakers, speeds, punctuation and padding sentences were tried with the current voice
model; none fixed it. It is a limit of this voice on very short text. Pitch measurements of the one-syllable recordings point the
same way: only the fourth tone has a pitch shape of its own; the other three are hard to tell apart.

**"Tones confirmed" is about 50% for phrases with any voice.** The control voice scored the same 51% on
phrases, so for phrases this figure measures the small tone recogniser's limits on game vocabulary more than
the voice. An unconfirmed tone is therefore *not* a detected error; it only means the audit cannot vouch for it.

Other checks: all 1,597 recordings decode with the game's audio library; none clips; loudness is even (peak
0.77 to 1.0); none is silent or cut short.

### 3. What the mod now does with this

`ChineseTerraria/Data/clip-audit.tsv` lists every recording that was not fully confirmed, and the mod reads it:

| Grade | Recordings | Meaning | Effect in the game |
|---|---|---|---|
| mute | 30 words | one or two syllables, and no recogniser could find the word in it | not played |
| unclear | 153 (123 words, 21 phrases, 6 sentences, 3 conversation lines) | fewer than two recognisers heard it exactly | played, but never used for a listening question |
| tones | 482 | heard right, tones not confirmed | played and used for "listen, what does it mean?", but not for "listen, which tones?" |
| good | 932 | heard right and tones confirmed | everything |

A phrase spoken word by word (a counted phrase such as 捡三块石头) is now only spoken if all of its words can
be played. Every muted word is still heard inside its phrases, which are clear.

What each recogniser heard for every recording is in [heard.tsv](heard.tsv), so a doubtful one can be looked up.

## Still open

1. **Single-word recordings.** The gating above stops the worst of them doing harm, but 30 words are silent in
   the dictionary and 123 more are doubtful. The current voice cannot do better. The one voice tested that
   can (a Matcha-TTS model trained on the Data Baker corpus: 80% of one-syllable words heard right against 25%)
   is worse on phrases and sentences (76% and 87% against 96% and 98%), would make the teacher speak with two
   voices, and its training data is licensed for non-commercial use only. That is a decision for the project
   owner, not for an audit, so nothing was changed.
2. **A native speaker's ear and eye.** Nothing here replaces it.
