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

- **Characters.** All Simplified. (鮟鱇鱼, angler fish, was the one exception; since 0.9.5 the mod uses the
  game's own name for it, 琵琶鱼.)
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
| mute | 2 words (30 before the second voice) | one or two syllables, and no recogniser could find the word in it | not played |
| unclear | 43 (10 words, 24 phrases, 6 sentences, 3 conversation lines; 153 before) | fewer than two recognisers heard it exactly | played, but never used for a listening question |
| tones | 514 (482 before) | heard right, tones not confirmed | played and used for "listen, what does it mean?", but not for "listen, which tones?" |
| good | 1,038 (932 before) | heard right and tones confirmed | everything |

A phrase spoken word by word (a counted phrase such as 捡三块石头) is now only spoken if all of its words can
be played. Every muted word is still heard inside its phrases, which are clear.

What each recogniser heard for every recording is in [heard.tsv](heard.tsv), so a doubtful one can be looked up.

## Afterwards: a second voice for single words (0.9.4)

The project owner asked for the second voice to be used only if it would sound better, so that was measured word
by word (`scripts/audit/second_voice.py`, results in [second-voice-heard.tsv](second-voice-heard.tsv)). The
Matcha-TTS Data Baker voice said all 528 words, forced to the readings in `words.tsv`, and each clip went to the
same three recognisers.

| Words | Count | Main voice heard right | Second voice heard right |
|---|---|---|---|
| One syllable | 117 | 30 | 101 |
| Two syllables | 214 | 164 | 170 |
| Three or more | 197 | 181 | 163 |

So it is better for one-syllable words, about level for two, and worse for longer ones. It was given a word
only where it won: a one-syllable word it was heard saying correctly, or a longer word whose main recording
was unclear or mute while its own was not. This voice is not the same twice (it starts from random noise), so the
recordings were audited again as made, and seven words whose recording came out worse than the main voice's went
back to the main voice. That leaves 142 words with the second voice: 96 of one syllable, 36 of two, 10 longer.
The other 386 words, and every phrase, sentence and conversation
line, stay with the main voice. Its clips are turned down 2 dB to match the main voice's loudness.

The whole set was then audited again as shipped ([heard.tsv](heard.tsv) is now from that run; the tables in section 2 are the original audit):

| Words | Heard right before | Heard right now | Tones confirmed now |
|---|---|---|---|
| One syllable | 25% | 83% | 66% |
| Two syllables | 76% | 92% | 55% |
| Three or more | 92% | 96% | 54% |

Word grades went from 30 mute, 123 unclear, 157 tones, 218 good to **7 mute, 39 unclear, 181 tones, 301 good**.

Two costs. The teacher now has two voices, which no measurement here can judge; only a listener can say whether
the change is jarring. And the second voice's training data (the Data Baker corpus) is licensed for
non-commercial use only, which the README states next to the voice credits.

## Afterwards: the game's own names, and retakes (0.9.5)

**Names.** The 104 differences from the game's Simplified Chinese names were each decided, after looking every
name up again by its exact game id (the first comparison had matched a few to unrelated entries). The rule: a
thing that exists only in the game takes the game's name; an everyday thing keeps the everyday word a learner
needs. 59 words changed, and with them 60 phrases:

- enemies, bosses and townspeople: 鸟妖 (was 鹰身女妖), 幻灵, 蠕虫, 蛇发女妖, 食人怪, 冰雪史莱姆, 冰雪蝙蝠, 冰雪巨人,
  暗黑法师, 不死矿工, 哥布林巫士, 巨型陆龟, 史莱姆之母, 愤怒翻滚怪, 黑隐士, 装甲幻影魔, 混沌精, 琵琶鱼, 丛林蜥蜴,
  蛾怪, 世界吞噬怪, 鹿角怪, 猪龙鱼公爵, 服装商, 税收官;
- items: 篝火, 控制杆, 链条, 可疑眼球, 金冠, 烈焰箭, 幌菊, 暗影之魂, 锡罐, 木匣, 金匣, 回忆药水, 挖矿头盔,
  赫尔墨斯靴, 幸运马掌, 水晶碎块, 诅咒焰, and all armour as 链甲 (was 胸甲) and 护胫 (was 护腿).

Kept on purpose, although the game says otherwise: 石头, 沙子, 木头, 黏土, 淤泥, 砂岩, 云, 冰块 (the game names
the block: 石块, 木材, ...); 兔子 (兔兔), 秃鹫 (秃鹰), 比目鱼 (偏口鱼), 橡子 (橡实); 箱子, 瓶子, 水桶, 牌子, 鱼竿, 飞刀,
啤酒, 南瓜派; the plain 铁剑/金剑/银剑 and 铁甲; the gems as 红宝石, 蓝宝石, 绿宝石, 紫水晶 (the game transliterates
two of them: 鲁比, 萨菲); and 双子魔眼 for the Twins. The 68 names that are a shorter or longer form of the game's
(土 for 土块) were left alone. The new readings were checked like the rest: three (控制杆 gǎn, 蛇发女妖 fà, 琵琶鱼
pa) needed a line in the pronunciation overrides, and the engine now reads all 1,597 lines as written. A learned
word that was renamed starts again in the dictionary.

**Retakes.** `scripts/audit/retake.py` gave every word still graded unclear or mute up to twelve takes in the
second voice and kept the first take graded good (or the best, if better than what was there). 43 of 54 improved.
Word grades are now **2 mute (凿, 东西), 10 unclear, 185 tones, 331 good**, and 173 words are in the second voice.
Heard right by two or more recognisers: one-syllable words 97%, two-syllable 97%, longer 99%. Choosing the best
of several takes with the same recognisers that grade them flatters these figures a little: some takes pass by
luck. Phrases have 24 unclear (was 21): three of the new names are harder for the recognisers.

## Afterwards: calligraphy (0.10.1)

Eight phrases and eight words were added for the calligraphy the teacher sells (挂福字, hang the character "good
fortune"; 福字, the character "good fortune"), which brings the mod to 520 phrases, 536 words and 1,621
recordings. They went through the same checks: the engine reads all 1,621 lines as written, and the 24 new
recordings were played to the three recognisers. Seven of the eight words and seven of the eight phrases were
heard right; 寿字 and 挂寿字 are graded unclear in both voices, so they are spoken but not used for listening
questions. The figures in the sections above are from before these were added.

## Afterwards: boss lines and word order (0.11.0)

Eight short lines were added for the teacher to say when a boss is defeated (打得好！, 你真厉害！, 太棒了！, 恭喜恭喜！,
你赢了！, 世界变了。, 你救了世界！, 我有新东西卖。), which makes 1,629 recordings. The engine first read 厉害 with a full
fourth tone on 害; it is now forced to the neutral tone we write (lìhai). All 1,629 lines are read as written.
Played to the recognisers, six of the eight were heard right, 你赢了 was heard with the right words but a
doubtful tone, and 打得好 was heard as 打的好, which sounds the same. An earlier wording, 恭喜你！, came out with
an extra syllable at the end and was replaced.

The word-order question has no recordings of its own. Its wrong answers are not made by shuffling: for each
of the nine sentence patterns, four orders were picked by hand that are wrong whatever the verb and thing
are. Orders that are also good Chinese were left out, among them 石头我挖了 (the thing put first as the topic),
我挖石头了, 我想不挖石头 and anything that puts the verb straight before 会 (学会 is a word). No native speaker has
checked this list.

## Still open

1. **Single-word recordings.** Much improved by the second voice (above), but 2 words are still silent in the
   dictionary and 10 are doubtful in both voices.
2. **A native speaker's ear and eye.** Nothing here replaces it.
