# Chinese Terraria

A Terraria mod that teaches you Mandarin Chinese while you play.

A teacher (老师, lǎoshī) names what you do in Chinese, out loud and on screen. Mine a stone block and you hear
"wā shítou" and see:

```
挖石头  ·  wā shítou  ·  mine stone
```

Every few minutes the teacher quizzes you on a phrase you have already seen. Answer right and you get a buff.
Answer wrong and you get a penalty. In multiplayer, the whole team shares the result.

The mod runs on [tModLoader](https://store.steampowered.com/app/1281930/tModLoader/), the free official mod
platform for Terraria. You need Terraria on Steam (or GOG) and tModLoader installed.

> **Status: first version, not yet played.** The code compiles against tModLoader, its logic is unit tested, and a
> tModLoader server loads it without errors. Nobody has played it in the game yet. Please run through the
> [test checklist](#test-checklist) and report what you see.

## What it does

- **Narration.** Mining, placing, crafting, picking things up and killing enemies show a line with the Chinese
  characters, the pinyin (pronunciation) and the English. 239 phrases to start with.
- **Voice.** The teacher says each phrase when it appears, reads each quiz question aloud, and says it again with
  the answer. Click a phrase in the dictionary to hear it again.
- **Quizzes.** The teacher shows a Chinese phrase and three English meanings. Click one, or press 1, 2 or 3.
  The pinyin appears with the answer.
- **Stakes.**
  - Right: *Teacher's Praise* for 2 minutes. You regenerate life, move faster and mine faster.
  - Wrong: *Teacher's Scolding* for 1 minute. You are slower and have less defense.
  - Harsh mode (off by default): a wrong answer also costs a quarter of your maximum life. It never kills you.
- **Dictionary.** Press **K** to see every phrase your character has met and how often you got it right or wrong.
  Progress is saved with the character.
- **Fair timing.** The teacher needs you to have seen at least 3 phrases, and never asks while a boss is alive,
  an enemy is near you, or you have the map, a menu, the chat or an NPC conversation open. Phrases you get wrong
  come up more often.

## The two modes

### Singleplayer

The game **pauses** while a question is open, so take your time. There is no timer.

### Multiplayer: shared fate

- The server picks one player at a time, in turn, and asks them about a phrase *they* have seen.
- Everyone sees the question. Only the chosen player can answer.
- The game does not pause. The player has 15 seconds; running out of time counts as wrong.
- **Everyone gets the result.** One right answer praises the whole team; one wrong answer scolds the whole team.
- If the chosen player is busy fighting, has not seen enough phrases, or leaves, the teacher moves on to the next
  player and nobody is punished.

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

Each player also has their own **Chinese Terraria Voice** settings:

| Setting | Default | Meaning |
|---|---|---|
| Teacher speaks | on | Play the spoken Chinese |
| Voice volume | 80 | How loud the teacher is, on top of the game's sound volume |

The dictionary key can be changed in **Settings → Controls → Keybindings**, under Chinese Terraria.

## What it does not do

- No speech recognition. The teacher speaks, but you answer by clicking or with the number keys.
- No internet access, no downloads and no other programs. The only messages it sends are the quiz messages
  between players and the server of the world you are already in (see `ChineseTerraria/Net/Packets.cs`).
- It does not change your world or your items. It only adds two buffs and saves your word list with your
  character.

## About the Chinese

The phrases are Simplified Chinese with tone-marked pinyin, written for this mod. They were **not reviewed by a
native speaker**, and names of Terraria-specific things (ores, monsters, bosses) are our own choices and may
differ from the official Chinese version of the game. If you spot a mistake, fix the line in
`ChineseTerraria/Data/phrases.tsv`.

Terraria's font may not have every pinyin tone letter (the third tone, as in ǎ, and toned ü are the likely gaps).
When a letter is missing, the mod shows the closest one the font has (ă for ǎ, plain ü for ǚ) and notes it in
`client.log`. The phrase file always keeps the correct pinyin.

### Adding or fixing phrases

`ChineseTerraria/Data/phrases.tsv` is a plain text file with one phrase per line and a tab between the five
fields:

```
mine	Stone	挖石头	wā shítou	mine stone
```

1. The action: `mine`, `place`, `craft`, `pickup` or `kill`.
2. Terraria's internal name of the thing: a tile name for `mine` and `place`, an item name for `craft` and
   `pickup`, an enemy name for `kill`. These are the names on the tModLoader wiki's
   [Vanilla Content IDs](https://github.com/tModLoader/tModLoader/wiki/Vanilla-Content-IDs) pages.
3. Chinese characters. 4. Pinyin. 5. English.

Each English meaning and each Chinese phrase should be used only once, so a quiz never shows two right answers.
Rebuild the mod afterwards. A new phrase is silent until you generate its clip (see below). A bad line is skipped and reported in tModLoader's log (`client.log`).

### The voice

The voice is synthetic: 239 clips made with the open-source Kokoro text-to-speech model (Apache License 2.0),
run locally, and stored in `ChineseTerraria/Sounds/Phrases`. To check them, every clip was fed back through a
speech recogniser: 221 came back as the right syllables, and the other 18 as near-homophones. Tones were checked
against the voice's pronunciation dictionary, but nobody has listened to the clips, so expect the odd flat or
strange reading.

To add clips for new phrases, or to fix a word the voice reads wrongly, see the notes at the top of
`scripts/voice/generate.py`.

## Test checklist

Things to try in the game, since they could not be tried while writing the mod:

**Singleplayer**

- [ ] The mod loads and appears in Manage Mods.
- [ ] Mining a dirt block shows `挖土 · wā tǔ · dig dirt` near the bottom of the screen, with the Chinese
      characters drawn properly (not as boxes).
- [ ] Chopping a tree, placing a torch, crafting a workbench, picking up wood and killing a slime each show a
      line.
- [ ] The pinyin tone marks are drawn (for example the ǎ in `kǎn shù` when chopping a tree). Check `client.log`
      for lines saying "The game font has no ...".
- [ ] The teacher says each phrase aloud, and the voice settings (on/off, volume) work.
- [ ] Repeating the same action does not repeat the line for about 20 seconds.
- [ ] After 3 different phrases and 3 minutes, away from enemies, a quiz opens and the game pauses.
- [ ] The question is read aloud even though the game is paused.
- [ ] Clicking an answer and pressing 1, 2 or 3 both work. The right answer turns green, a wrong pick red, and the
      pinyin appears.
- [ ] A right answer gives Teacher's Praise; a wrong one gives Teacher's Scolding.
- [ ] K opens the dictionary, the mouse wheel scrolls it, clicking a phrase says it, and K or Close shuts it.
- [ ] After saving and re-entering the world, the dictionary still has your phrases.

**Multiplayer**

- [ ] A friend can join with the mod.
- [ ] A quiz shows on both screens with the chosen player's name. Only that player can answer.
- [ ] Both players get the same buff or debuff, and a chat line explains the result.
- [ ] Letting the timer run out counts as wrong.
- [ ] The next quiz goes to the other player.
- [ ] If the chosen player leaves mid-question, the question disappears and nobody is punished.

## For developers

```
ChineseTerraria/            the mod
  Core/                     plain C# with no Terraria code: phrases, progress, quiz building, turn order
  Content/                  hooks into the game, buffs, settings
  Systems/                  when to ask, the multiplayer referee, drawing
  UI/                       narration line, quiz panel, dictionary
  Net/                      the multiplayer messages
  Data/phrases.tsv          the phrase list
  Sounds/Phrases/           one voice clip per phrase
tests/ChineseTerraria.Tests unit tests for Core and for the phrase list
scripts/voice/              how the voice clips are generated
docs/superpowers/           the design and the build plan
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

The setup script downloads tModLoader from its official GitHub releases into `.tml/`. The build writes
`ChineseTerraria.tmod` into tModLoader's `Mods` folder.
