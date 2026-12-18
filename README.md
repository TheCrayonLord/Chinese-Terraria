# Chinese Terraria

A Terraria mod that teaches you Mandarin Chinese while you play.

A teacher (老师, lǎoshī) names what you do in Mandarin, out loud and on screen. Mine a stone block and you hear
"wā shítou" and see:

```
挖石头  ·  wā shítou  ·  mine stone
挖 wā: dig; mine   +   石头 shítou: stone
```

Every few minutes the teacher quizzes you on something you have already met. Answer right and you get a buff.
Answer wrong and you get a penalty. In multiplayer, the whole team shares the result.

It teaches **Mandarin** (普通话), in Simplified characters with Hanyu Pinyin. Mandarin has four tones (mā, má,
mǎ, mà); some syllables are unstressed and carry no tone mark, like the *tou* in *shítou*. It is not Cantonese.

The mod runs on [tModLoader](https://store.steampowered.com/app/1281930/tModLoader/), the free official mod
platform for Terraria. You need Terraria on Steam (or GOG) and tModLoader installed.

> **Status: not yet played.** The code compiles against tModLoader, its logic and word lists are unit tested, and
> a tModLoader server loads it without errors. Nobody has played it in the game yet, and no native speaker has
> checked the Chinese or listened to the voice. Please run through the [test checklist](#test-checklist) and
> report what you see.

## What it does

- **Narration.** The teacher names what you do: mining, placing, crafting, picking things up, killing enemies,
  talking to townspeople, fishing, eating and drinking, buying and selling, putting on armour and accessories,
  getting on a mount, walking into a new kind of place (jungle, desert, the Underworld...), and things that
  happen (night falls, it rains, you die). 520 phrases, built from 536 words, from the first copper pickaxe to
  hardmode bars, souls and the invasion bosses.
- **Counting.** Pick up or craft several things at once and the teacher counts them, with the counter word
  (measure word) that Mandarin puts between a number and a thing: 捡三块石头 (jiǎn sān kuài shítou, "pick up
  three stones"), 捡两条鱼 ("pick up two fish"). The numbers and 27 counter words are words in your dictionary
  like any other.
- **Words, not only phrases.** The first time you meet a phrase, a second line breaks it into its words. Each
  word is learned and quizzed on its own, so you can tell the verb from the thing.
- **Whole sentences.** Once you have answered a phrase right, the teacher starts saying what you did as a
  sentence: 我挖了石头 (wǒ wā le shítou, "I mined stone").
- **Voice.** The teacher says each phrase, word and sentence when it appears, reads quiz questions aloud, and
  says the answer again afterwards. Click a row in the dictionary, or *Hear it again* in a quiz, to replay it.
- **Ten kinds of question**, opening up as you learn (see [Ranks](#ranks)):
  1. *Meaning*: Chinese shown, pick the English.
  2. *Listening*: Chinese heard but not shown, pick the English.
  3. *Reverse*: English shown, pick the Chinese.
  4. *Counter*: 一 ? 石头. Pick the counter word that goes with the thing (块). 个, which can stand in for most
     counters in everyday speech, is never offered as a wrong answer.
  5. *Pinyin*: characters shown, pick the pinyin with the right tones.
  6. *Tone*: which of the four tones does this syllable have?
  7. *Character*: the meaning and pinyin are shown; pick the word written correctly among look-alikes
     (石头, 右头, 后头, 石买). Trains the eye to tell similar characters apart.
  8. *Sentence*: a full sentence built around a phrase you know, such as 我想挖石头 ("I want to mine stone") or
     别挖石头! ("Don't mine stone!"). Pick the English.
  9. *Tone listening*: the word is heard but not shown; pick the pinyin with the tones you heard (shítou,
     shìtou, shǐtou, shītou). Every wrong choice is exactly one tone off. Only asked where the tones are said
     as written: nothing with 一 or 不, no two third tones in a row, and no single syllables.
  10. *Word order*: the English of a sentence is shown ("I want to mine stone"); pick the Chinese with its
      words in the right order (我  想  挖  石头, not 我  挖  想  石头). The wrong choices use the same words and
      were chosen by hand for each sentence pattern, so that none of them is another correct way to say it.
- **Look-alike enemies count.** A bald zombie, a sleepy eye or a pantless skeleton teaches the same phrase as
  the plain one (over 120 of the game's variants are covered).

  Click an answer or press its number key. With the answer you see the pinyin, the meaning and the words the
  phrase is made of. Wrong answers are taken from the same family as the right one
  (verbs for a verb, monsters for a monster), so you cannot guess by elimination.
- **Review that adapts.** Each right answer makes an item come back later (after 2, 4, 10, 30, then 90
  quizzes); a wrong answer brings it back soon. Three right answers in a row *master* an item; slip on a
  mastered item and one right answer restores it. Only 12 unmastered items are in rotation at once, and reviews
  take at most every other quiz, so neither new nor old material buries you.
- **Stakes.**
  - Right: *Teacher's Praise* for 2 minutes: you regenerate life, move faster and mine faster. Each right answer
    in a row adds 20 seconds, up to 5 minutes, and the teacher cheers at 3, 5, 10 and 20 in a row.
  - Wrong: *Teacher's Scolding* for 1 minute: you are slower and have less defense.
  - Harsh mode (off by default): a wrong answer also costs a quarter of your maximum life. It never kills you.
- **Practice.** Press **L** for a question whenever you like. Nothing is won or lost, but the answer counts
  towards what you know. In multiplayer a practice question is yours alone.
- **Tone colours.** In the dictionary and with quiz answers, each pinyin syllable is coloured by its tone:
  1st red, 2nd orange, 3rd green, 4th blue, neutral grey.
- **Dictionary.** Press **K** for everything your character has met: a Phrases tab and a Words tab, sorted A to Z,
  weakest first or newest first, with how well you know each item, your rank, your streak, your overall accuracy and a bar showing
  how far the next rank is. Click the search box and type English ("stone"), pinyin without tones ("shitou") or
  Chinese to find something. Progress is saved with the character.
- **The teacher in town.** Once you have met ten phrases, 老师 (lǎoshī, the teacher) moves into a free house,
  like any other townsperson. Talk to her and she greets you in Mandarin, aloud, and tells you how far you have
  come. Her first button is *Today's lesson* when one is ready and *Chat in Chinese* otherwise; her shop sells a Pocket Dictionary (opens the dictionary), a Quiz
  Bell (rings for a practice question) and Praise Scrolls (two minutes of Teacher's Praise without a question).
  She stocks more as the world's bosses fall, and a new piece of calligraphy with each step:

  | When | New in her shop |
  |---|---|
  | From the start | Calligraphy 学 (*xué*, to study) |
  | Eye of Cthulhu | **Scholar's Brush** (accessory: praise lasts half as long again and adds 6% damage), calligraphy 永 (*yǒng*, forever) |
  | Eater of Worlds or Brain of Cthulhu | **Jade Pendant** (accessory: a wrong answer no longer lowers your defence) |
  | Skeletron | **Ink Stone** (an extra lesson on demand; all right earns a scroll), calligraphy 师 (*shī*, teacher) |
  | Hardmode | **Master's Scroll** (five minutes of Master's Praise, a stronger praise), calligraphy 福 (*fú*, good fortune) |
  | Any mechanical boss | Calligraphy 道 (*dào*, the way) |
  | Plantera | **Teacher's Fan** (a returning thrown weapon, up to 50% stronger with a run of 25 right answers), calligraphy 龙 (*lóng*, dragon) |
  | Golem | Calligraphy 寿 (*shòu*, long life) |
  | Moon Lord | Calligraphy 天 (*tiān*, heaven) |

  Calligraphy hangs on a wall (three tiles square). Hanging one is narrated like any other action (挂福字,
  *guà fú zì*, hang the character "good fortune"), so each character joins your dictionary and the quizzes.
  Pointing at it shows the character, its pinyin and meaning, and
  standing near it gives Scholar's Calm: a little healing, and a scolding passes twice as fast. Walking her whole
  path earns a **Graduation Cap** to wear. The calligraphy is written with Ma Shan Zheng, a brush typeface under
  the SIL Open Font License; only pictures made from it are in the mod.
  When a boss is defeated for the first time in a world she says so in the chat, in Chinese with pinyin and
  English and in her voice (打得好！ *dǎ de hǎo!* Well fought!), with a line of its own for the start of
  hardmode and for the Moon Lord, and she tells you what is new in her shop (我有新东西卖。).
  In multiplayer she arrives when any player has met ten phrases.
- **Conversations.** *Chat in Chinese* starts a short exchange: the teacher says something (你好吗? "How are
  you?") and you pick what to say back from four replies written in characters and pinyin (我很好，谢谢。).
  Both sides are spoken aloud. Sixteen exchanges, nothing won or lost. Afterwards the chat tells you what
  your reply meant if it was the wrong one.
- **A path to follow.** Twelve goals, five things each, from "First steps" (dig dirt, chop a tree, make a
  workbench) to "Deeper" (obsidian, the Underworld). No goal depends on luck such as rain or a blood moon. The teacher tells you the next thing to
  try, the *Path* button in the dictionary shows the goal you are on, and each goal finished earns a Praise
  Scroll. Goals are done in order; where worlds differ (copper or tin), either counts.
- **A daily lesson.** Once a day (by your computer's calendar) the teacher's first button reads *Today's
  lesson*: five questions in a row on the things you know least well. Nothing is lost for a mistake. Four right
  earns five minutes of Teacher's Praise; all five earns a Praise Scroll as well.
- **Fair timing.** The teacher needs you to have met at least 3 things, and never asks while a boss is alive,
  an enemy is near you, or you have the map, a menu, the chat or an NPC conversation open.

### Ranks

| Rank | Items ever mastered | Questions |
|---|---|---|
| 初学者 Beginner | 0 | Meaning, three choices |
| 学徒 Apprentice | 8 | adds Listening, Reverse and Counter, four choices |
| 学者 Scholar | 25 | adds Pinyin, Tone, Tone listening, Character, Sentence and Word order |
| 大师 Master | 80 | the same questions; the title is the reward |

You can fix the difficulty instead of following your rank; see [Settings](#settings).

## The two modes

### Singleplayer

The game **pauses** while a question is open, so take your time. There is no timer.

### Multiplayer: shared fate

- The server picks one player at a time, in turn, and asks them about something *they* have met, at *their*
  rank.
- Everyone sees the question. Only the chosen player can answer.
- The game does not pause. The player has 15 seconds; running out of time counts as wrong.
- **Everyone gets the result.** One right answer praises the whole team; one wrong answer scolds the whole team.
  If that is too harsh for your group, the host can set *Wrong answers in multiplayer* to **Softened**: praise
  is still shared, but only the player who answered is scolded.
- If the chosen player is busy fighting, has not met enough things, or leaves, the teacher moves on to the next
  player and nobody is punished.
- The server works out the right answer itself from its own copy of the word list, so a tampered game cannot
  claim a wrong answer was right.

Every player needs the mod. When you use *Host & Play* or join a server, tModLoader offers to download the mods
the host is running.

## Install

### The easy way: use the built file

1. Download [`release/ChineseTerraria.tmod`](release/ChineseTerraria.tmod) from this repository.
2. Put it in your tModLoader `Mods` folder:
   - Windows: `Documents\My Games\Terraria\tModLoader\Mods`
   - macOS: `~/Library/Application Support/Terraria/tModLoader/Mods`
   - Linux: `~/.local/share/Terraria/tModLoader/Mods`
3. Start tModLoader, open **Workshop → Manage Mods**, switch **Chinese Terraria** on, and press **Reload Mods**.

The file was built with tModLoader 2026.10. If your tModLoader refuses it, build it yourself as below.

### Build it yourself

This is the way to be sure the mod you run is exactly the code in this repository.

1. Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
2. Copy the `ChineseTerraria` folder from this repository into your tModLoader `ModSources` folder (it sits next
   to the `Mods` folder above). The folder must keep the name `ChineseTerraria`.
3. In tModLoader open **Workshop → Develop Mods** and press **Build + Reload** next to Chinese Terraria.

## Settings

**Workshop → Manage Mods → Chinese Terraria → Config** (or Settings → Mod Configuration in a world). In
multiplayer the host's settings apply to everyone, and only the host can change them.

| Setting | Default | Meaning |
|---|---|---|
| Minutes between quizzes | 3 | How long the teacher waits between questions (1 to 30) |
| Seconds to answer (multiplayer) | 15 | Time limit when the game cannot pause (5 to 60) |
| Harsh mode | off | A wrong answer also costs a quarter of your maximum life |
| Wrong answers in multiplayer | Shared | Shared: everyone is scolded. Softened: only the player who answered |

Each player has their own **Chinese Terraria Study** settings:

| Setting | Default | Meaning |
|---|---|---|
| Difficulty | Auto | Auto follows your rank; or fix it at Beginner, Apprentice or Scholar |
| Ask about single words | on | Quiz the words inside phrases, not only whole phrases |
| Ask about whole sentences | on | Sentence and Word order questions (from Scholar) |
| Narrate in whole sentences | on | "I mined stone" instead of "mine stone" once you know the phrase |
| Count things | on | Count a stack you pick up or craft, with its counter word |
| Colour pinyin by tone | on | Colour each syllable by its tone in the dictionary and with quiz answers |
| Hide English for mastered phrases | off | Mastered phrases are narrated in Chinese only, so you recall the meaning |

and their own **Chinese Terraria Voice** settings:

| Setting | Default | Meaning |
|---|---|---|
| Teacher speaks | on | Play the spoken Chinese |
| Voice volume | 80 | How loud the teacher is, on top of the game's sound volume |

The dictionary and practice keys can be changed in **Settings → Controls → Keybindings**, under Chinese Terraria.

## What it does not do

- No speech recognition. The teacher speaks, but you answer by clicking or with the number keys.
- No internet access, no downloads and no other programs. The only messages it sends are the quiz messages
  between players and the server of the world you are already in (see `ChineseTerraria/Net/Packets.cs`).
- No town NPC and no new items. The teacher is a voice and a portrait, not a character in the world.
- It does not change your world or your items. It only adds two buffs and saves your word list with your
  character.

## About the Chinese

Everything is Mandarin: Simplified characters and tone-marked Hanyu Pinyin, written for this mod. It was **not
reviewed by a native speaker**. It has been checked by machine against open-source references: every word
against the CC-CEDICT dictionary, all pinyin against a second source, every character for being Simplified, and
every game thing against the game's own Chinese name ([docs/audit](docs/audit/README.md) has what was found and
what was changed). Names of Terraria-specific things are often our own everyday words where the official
Chinese version uses a game term (石头 for the game's 石块, 兔子 for 兔兔). If you spot a mistake, fix the line
in `ChineseTerraria/Data/phrases.tsv` or `words.tsv`.

Two things to know about the tones:

- Pinyin is written with each syllable's own tone. In speech some tones shift next to each other (two third
  tones in a row, as in *huǒbǎ*, are said second-then-third). The voice does this; the spelling does not, which
  is the normal way to write pinyin. A Tone question always asks for the written tone.
- 一 and 不 are the exception: inside a word or phrase they are written the way they are said (*yìqǐ*,
  *yí kuài*, *bú kèqi*), as most textbooks do, so what you read is what you hear. On their own they are *yī*
  and *bù*.
- The sentence patterns are simple textbook grammar (我…了, 我在…, 我想…, 我不想…, 我会…, 我喜欢…, 别…!,
  我们一起…吧, 你想…吗?). Applied mechanically to 400 phrases, a few sentences will sound odd ("I like killing
  the Wall of Flesh"), and their English can be slightly unnatural.

Terraria's font may not have every pinyin tone letter (the third tone, as in ǎ, and toned ü are the likely gaps).
When a letter is missing, the mod shows the closest one the font has (ă for ǎ, plain ü for ǚ) and notes it in
`client.log`. The data files always keep the correct pinyin.

### Adding or fixing phrases

`ChineseTerraria/Data/phrases.tsv` is a plain text file with one phrase per line and a tab between the five
fields:

```
mine	Stone	挖石头	wā shítou	mine stone
```

1. The action: `mine`, `place`, `craft`, `pickup`, `kill`, `talk`, `fish`, `use`, `buy`, `sell`, `wear`,
   `ride`, `enter` or `event`.
2. What it is about. For most actions this is Terraria's internal name: a tile name for `mine` and `place`; an
   item name for `craft`, `pickup`, `fish`, `use`, `buy`, `sell` and `wear`; an NPC name for `kill` and `talk`. These are
   the names on the tModLoader wiki's
   [Vanilla Content IDs](https://github.com/tModLoader/tModLoader/wiki/Vanilla-Content-IDs) pages. `fish`, `buy`
   and `sell` also accept `Any`, used when there is no line for the exact item. `ride`, `enter` and `event` use the fixed
   names listed in `ChineseTerraria/Core/Phrase.cs` (`Jungle`, `Night`, ...).
3. Chinese characters. 4. Pinyin. 5. English, starting with the verb ("mine stone").

Every phrase must be made of words from `ChineseTerraria/Data/words.tsv`, so add any new word there too:

```
石头	shítou	shí tou	stone	mine
```

That is the word, its pinyin, the pinyin again with a space between syllables (one per character), the English,
and a group. Words in the same group are used as each other's wrong answers; verbs use the group `verb`. A
thing that can be counted has a sixth field, its counter word (`石头 ... mine 块`), which must itself be a word
in the group `measure`. An
action phrase must be exactly one verb followed by one thing, so it can be turned into sentences.

Each English meaning and each Chinese phrase should be used only once, so a quiz never shows two right answers.
Rebuild the mod afterwards. `dotnet test tests/ChineseTerraria.Tests` checks all of these rules. A new phrase is
silent until you generate its clip (see below). A bad line is skipped and reported in tModLoader's log
(`client.log`).

### The voice

The voice is synthetic: 1,629 clips (every phrase, every word, an "I did it" sentence for every action
phrase, the teacher's ten greetings, her eight lines for defeated bosses and the 43 lines of her conversations) made with open-source text-to-speech run locally, and stored in
`ChineseTerraria/Sounds`. There are two voices. The main one, Kokoro (Apache License 2.0), says every phrase,
sentence and conversation line and most words. A second one says 173 single words the main voice could not say
clearly (see below): a Matcha-TTS model trained on the Data Baker corpus, **which is licensed for non-commercial
use only**. This mod is free; anyone who wants to sell something built on it must first regenerate those 173
clips with another voice (`scripts/voice/second-voice-words.txt` lists them). The other sentence patterns are shown but not spoken, and a counted phrase is spoken
word by word from the word clips. The clips are compressed harder than before (about a quarter smaller each;
a clip this short is mostly file header, so there is little more to gain), which keeps the download at about
14 MB even with 245 more clips.

To check them, every clip was decoded with the game's own audio library (all 1,629 play), and the whole
set went through a full audit ([docs/audit](docs/audit/README.md)): how the voice engine reads each line was
compared with the written pinyin (every line now agrees; 19 words it read with the wrong tone were corrected in
`scripts/voice/pronunciation-overrides.txt`), and every clip was played back to three open-source speech
recognisers, one of which hears tones.

What that found, plainly: **sentences, conversations and phrases came out well; short single words did not.**
Two or more recognisers heard exactly the written syllables in 98% of the sentences and 96% of the phrases, but
in only 76% of the two-syllable words and 25% of the one-syllable words, where the main voice tends to add a
sound before or after the word and let the tone fall.

So every word was also said by the second voice and judged the same way, and the second voice was given a word
only where the evidence favoured it: a one-syllable word it was heard saying correctly, or a longer word whose
main recording was unclear while its own was not (`scripts/audit/second_voice.py`). The words still unclear after that were retaken: the
second voice never says a word quite the same way twice, so each got up to twelve takes and the first one the
recognisers understood was kept (`scripts/audit/retake.py`; 173 words in all are now in the second voice). On the
clips as shipped, one- and two-syllable words are now heard right 97% of the time (were 25% and 76%); keeping
the best of several takes flatters that figure a little. Changing voice mid-lesson is the price: a word clicked in the dictionary, or
a counted phrase spoken word by word, may be in a slightly different voice from the phrase around it.

The mod still uses the audit's result (`Data/clip-audit.tsv`):

- 2 word clips nobody could make out in either voice (凿 and 东西) are not played at all (was 30);
- a clip that fewer than two recognisers heard correctly (10 words, was 123) is never used for a listening question;
- the tone-listening question only uses clips whose tones the tone recogniser confirmed.

You still hear every one of those words inside its phrases, which are clear. No person has listened to the
clips yet; a native speaker's ear is still the missing check.

To add clips for new phrases, or to fix a word the voice reads wrongly, see the notes at the top of
`scripts/voice/generate.py`.

## Test checklist

Things to try in the game, since they could not be tried while writing the mod:

**Singleplayer**

- [ ] The mod loads and appears in Manage Mods.
- [ ] Mining a dirt block shows `挖土 · wā tǔ · dig dirt` near the bottom of the screen, with the Chinese
      characters drawn properly (not as boxes), and a second line with the two words.
- [ ] Chopping a tree, cutting grass with a sword, placing a torch, crafting a workbench, picking up wood and
      killing a slime each show a line.
- [ ] A bomb, or another player, breaking blocks near you does **not** show a line.
- [ ] Talking to the Guide, catching a fish, drinking a healing potion, buying and selling at the Merchant each
      show a line.
- [ ] Walking into another biome, nightfall, daybreak, rain, dying and respawning each show a line.
- [ ] The pinyin tone marks are drawn (for example the ǎ in `kǎn shù` when chopping a tree). Check `client.log`
      for lines saying "The game font has no ...".
- [ ] The teacher says each phrase aloud, and the voice settings (on/off, volume) work.
- [ ] Repeating the same action does not repeat the line for about 20 seconds.
- [ ] After 3 different things and 3 minutes, away from enemies, a quiz opens and the game pauses.
- [ ] The quiz panel has a frame and the teacher's portrait, and long text shrinks to fit.
- [ ] The question is read aloud even though the game is paused, and *Hear it again* replays it.
- [ ] Clicking an answer and pressing its number both work. The right answer turns green, a wrong pick red, and
      the pinyin and meaning appear.
- [ ] A right answer gives Teacher's Praise; a wrong one gives Teacher's Scolding.
- [ ] After a right answer, repeating that action is narrated as a sentence (我挖了土 · I dug dirt).
- [ ] The large characters in a quiz, and in the look-alike answers, are sharp rather than blurry, and sit centred in
  their space (they are drawn from the game's large font, not the small one stretched)
- [ ] Picking up a stack of several blocks shows a counted line (捡三块石头) and the words are spoken one after
      another without overlapping or being cut off.
- [ ] Putting on a helmet or an accessory, and getting on a mount or into a minecart, each show a line.
      Entering the world wearing armour does not.
- [ ] In the dictionary, clicking the search box and typing filters the list; letters typed there do not close
      the dictionary or trigger other keys; Escape, Enter or a click elsewhere leaves the box.
- [ ] From Apprentice, a Counter question (一 ? 石头) appears for a word answered right once.
- [ ] After ten phrases the teacher arrives (with a free house) and walks, stands, sits and fights with a
      sensible-looking sprite; her head shows on the map and in the housing menu.
- [ ] Talking to her shows a greeting in characters, pinyin and English, spoken aloud. *Quiz me* closes the
      conversation and opens a practice question. *Shop* sells three items, and each does what it says.
- [ ] *Today's lesson* asks five questions one after another, shows "lesson, question 2 of 5" in the title, and
      ends with a score in chat and the reward. Afterwards the button reads *Quiz me* until the next day.
- [ ] Picking up two different things at once shows both lines, the newer under the older (up to three), and
      both are spoken one after the other.
- [ ] With the game's own language set to Chinese, enemy and item names match the mod's for game-specific
      things (鸟妖 harpy, 篝火 campfire, 铜链甲 copper chainmail, 鹿角怪 Deerclops); everyday things keep the
      everyday word (石头, 木头, 兔子).
- [ ] The teacher's shop grows with the world: the Scholar's Brush appears after the Eye of Cthulhu, the Jade
      Pendant after the Eater of Worlds or Brain, the Ink Stone after Skeletron, the Master's Scroll in hardmode
      and the Teacher's Fan after Plantera, each doing what its tooltip says.
- [ ] A calligraphy scroll hangs on a wall as a 3 x 3 picture with a readable character, is narrated when hung
      (挂福字) and then appears in the dictionary, shows its meaning when pointed at, gives Scholar's Calm nearby, and drops as the same item when broken.
- [ ] Defeating a boss for the first time makes the teacher speak in the chat and aloud, once, and name what
      is new in her shop; entering a world where bosses are already defeated says nothing.
- [ ] At Scholar rank a *Word order* question appears now and then: English on top, four orderings of the
      same Chinese words below, all fitting inside their buttons.
- [ ] The Graduation Cap sits on the player's head (not floating above or sunk into it) standing and walking.
- [ ] The Teacher's Fan flies out and returns, and its damage number grows with a run of right answers.
- [ ] When an enemy comes near the teacher she throws a spinning book at it (not a shuriken), and it hurts the
      enemy but never a player.
- [ ] In the dictionary, 凿 is silent when clicked (its single-word clip failed the audit in both voices) while
      凿冰 is spoken. 挖, 水, 土 and 十 are spoken clearly, in the second voice, at about the same loudness as the first. 东西 inside 买东西 sounds like *dōngxi*, with a light second syllable.
- [ ] The counter question's answer reads *yí kuài shítou* (not *yī*), and 一起 is shown as *yìqǐ*.
- [ ] At Scholar, a Tone listening question shows "? ? ?", plays the word, and offers four pinyin spellings that
      differ in one tone mark only.
- [ ] Killing a variant zombie (bald, raincoat, torch) narrates 杀僵尸, and tin, lead, tungsten or platinum armour
      narrates when put on.
- [ ] At Scholar, a Character question shows four look-alike spellings, all drawn properly (no boxes).
- [ ] *Chat in Chinese* closes the conversation window and shows the teacher's line with four replies; both the
      line and the right reply are spoken; the scores in the dictionary do not change.
- [ ] The *Path* button in the dictionary shows the current goal with "done" and "to do" rows; finishing a goal
      gives a chat line and a Praise Scroll. An old character with much already met gets several at once.
- [ ] K opens the dictionary; the tabs and sort buttons work; the mouse wheel scrolls it; clicking a row says
      it; K or Close shuts it.
- [ ] The pinyin in the dictionary and with quiz answers is coloured by tone, with the pieces lined up properly.
- [ ] L opens a practice question; answering it gives no buff or debuff.
- [ ] A new character gets the two welcome lines in chat.
- [ ] After saving and re-entering the world, the dictionary still has your phrases, levels and streak.
- [ ] Setting Difficulty to Scholar brings pinyin, tone and sentence questions (for items answered right once),
      with four choices and keys 1 to 4.
- [ ] A character from an earlier version of the mod keeps their phrases.

**Multiplayer**

- [ ] A friend can join with the mod.
- [ ] A quiz shows on both screens with the chosen player's name. Only that player can answer.
- [ ] Both players get the same buff or debuff, and a chat line explains the result.
- [ ] With *Wrong answers in multiplayer* set to Softened, only the answering player is scolded.
- [ ] Letting the timer run out counts as wrong.
- [ ] The next quiz goes to the other player.
- [ ] A practice question (L) shows only on your own screen and does not stop the game.
- [ ] If the chosen player leaves mid-question, the question disappears and nobody is punished.

## For developers

```
ChineseTerraria/            the mod
  Core/                     plain C# with no Terraria code: words and phrases, pinyin, sentences,
                            spaced repetition, quiz building and checking, turn order
  Content/                  hooks into the game, buffs, settings
  Systems/                  when to ask, the multiplayer referee, drawing
  UI/                       narration line, quiz panel, dictionary
  Net/                      the multiplayer messages
  Data/                     phrases.tsv, words.tsv, and the teacher's greetings.tsv, dialogues.tsv and goals.tsv
  Images/                   the panel frame and the teacher's portrait
  Sounds/                   voice clips: Phrases, Words, Sentences, Greetings, Dialogues
tests/ChineseTerraria.Tests unit tests for Core and for the word and phrase lists
scripts/voice/              how the voice clips are generated
docs/superpowers/           the design and the build plan
docs/teacher-designs/       the three sketches for the teacher, and the sprite sheet that was built from sketch A
scripts/art/                how the teacher's sprites are drawn
```

To build and test outside the game (Linux or macOS, with the .NET 8 SDK, `curl` and `unzip`):

```bash
./scripts/setup-dev.sh
```

```bash
dotnet test tests/ChineseTerraria.Tests
```

```bash
(cd ChineseTerraria && dotnet build)
```

The tests include a simulated session (`SessionTests.cs`): pretend players meet phrases from the real lists
while the multiplayer referee takes turns asking them, with every message passing through the real message
format and some players cheating, stalling or leaving. It is the closest thing to playing that runs without the
game.

The setup script downloads tModLoader from its official GitHub releases into `.tml/`. The build writes
`ChineseTerraria.tmod` into tModLoader's `Mods` folder.
