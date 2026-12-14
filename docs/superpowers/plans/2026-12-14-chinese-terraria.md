# Chinese Terraria Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A tModLoader mod that narrates the player's actions in Mandarin and quizzes them, alone or with shared fate in multiplayer.

**Architecture:** Pure C# logic with no Terraria references lives in `ChineseTerraria/Core/` and is unit tested by a separate xUnit project that links those files. Thin tModLoader classes (hooks, UI, packets) call into Core. In multiplayer the server only schedules and referees; each client builds its own quiz from its own progress.

**Tech Stack:** C# 12, .NET 8, tModLoader (build `TML_2026_10`, downloaded from its GitHub releases), xUnit.

**Spec:** `docs/superpowers/specs/2026-12-14-chinese-terraria-design.md`

## Global Constraints

- No network access, downloads or process launching anywhere in the mod. Only tModLoader `ModPacket`s.
- No code, phrases, screens or characters taken from any other language-learning mod.
- Files in `Core/` must not reference `Terraria`, `Microsoft.Xna` or `ReLogic`.
- Mod internal name and folder: `ChineseTerraria`. Tests live outside that folder so tModLoader never compiles them.
- Defaults: quiz interval 3 minutes, multiplayer timer 15 seconds, at least 3 seen phrases before any quiz, praise buff 2 minutes, scolding debuff 1 minute, harsh mode off and costing 25% of maximum life, never below 1.
- No quiz opens while a hostile enemy is near the answering player or a boss is alive.

## Review Focus

- Fewer than 3 seen phrases, or fewer than 3 distinct English meanings among all phrases: no quiz, no crash. (Task 3)
- Two phrases share the same English meaning: it must never appear as a wrong answer next to the right one. (Task 3)
- A malformed or duplicate line in the phrase file: skipped and reported, the rest still loads. (Task 2)
- Saved progress names a phrase that no longer exists: ignored on load. (Task 3)
- The answering player leaves mid-quiz in multiplayer: the quiz is cancelled with no penalty for anyone. (Task 3 for turn order, Task 6 for the cancel)

---

## File Structure

```
README.md
scripts/setup-dev.sh                      download tModLoader, write ModSources/tModLoader.targets (dev container only)
ChineseTerraria/
  ChineseTerraria.csproj, build.txt, description.txt
  ChineseTerraria.cs                      Mod class, HandlePacket
  Data/phrases.tsv                        the phrase list
  Localization/en-US_Mods.ChineseTerraria.hjson
  Core/Phrase.cs                          Phrase record, ActionKind enum
  Core/PhraseBook.cs                      parse the tsv, look up by action
  Core/Progress.cs                        per-character seen/right/wrong counts
  Core/NarrationThrottle.cs               per-phrase cooldown
  Core/QuizBuilder.cs                     Quiz record, build a quiz from progress
  Core/TurnOrder.cs                       whose turn in multiplayer
  Content/LearnerPlayer.cs                ModPlayer: progress save/load, pickup, kill, keybind, apply result
  Content/ActionTiles.cs                  GlobalTile: mine, place
  Content/ActionItems.cs                  GlobalItem: craft
  Content/Buffs/TeachersPraise.cs (+png)  Content/Buffs/TeachersScolding.cs (+png)
  Content/LearnConfig.cs                  ModConfig
  Systems/QuizSystem.cs                   scheduling, singleplayer flow, server referee, client state
  Systems/LearnUISystem.cs                registers the three UI layers
  UI/NarrationLine.cs  UI/QuizPanel.cs  UI/DictionaryPanel.cs
  Net/Packets.cs                          packet ids and read/write helpers
tests/ChineseTerraria.Tests/              xUnit project linking ../../ChineseTerraria/Core/*.cs and Data/phrases.tsv
```

### Task 1: Skeleton that builds

**Files:** `scripts/setup-dev.sh`, `ChineseTerraria/ChineseTerraria.csproj`, `build.txt`, `description.txt`, `ChineseTerraria.cs`, `tests/ChineseTerraria.Tests/ChineseTerraria.Tests.csproj`, `.gitignore`

- [ ] The mod csproj imports `..\tModLoader.targets` (the tModLoader convention, so the folder works when dropped into a player's `ModSources`). In the dev container `scripts/setup-dev.sh` makes `ModSources/ChineseTerraria` a symlink to the repo's mod folder.
- [ ] The test csproj targets `net8.0`, references `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, and compiles `../../ChineseTerraria/Core/**/*.cs`.
- [ ] Verify: `dotnet build` in the mod folder prints `Build succeeded` and produces `ChineseTerraria.tmod`; `dotnet test tests/ChineseTerraria.Tests` runs (zero tests is fine here).
- [ ] Commit.

### Task 2: Phrase book

**Produces:**
```csharp
public enum ActionKind { Mine, Place, Craft, Pickup, Kill }
public sealed record Phrase(string Key, ActionKind Kind, string Target, string Hanzi, string Pinyin, string English);
public sealed class PhraseBook {
    public static PhraseBook Parse(string tsv, out List<string> problems);
    public IReadOnlyList<Phrase> All { get; }
    public Phrase? Find(ActionKind kind, string target);   // target is the tModLoader id name, e.g. "Stone"
    public Phrase? ByKey(string key);
}
```
`phrases.tsv` columns, tab separated: `kind  target  hanzi  pinyin  english`. Lines starting with `#` and blank lines are ignored. `Key` is `kind:target` in lower-case kind, e.g. `mine:Stone`.

- [ ] Tests (fail first): parses a good line; skips a line with the wrong number of fields and reports it in `problems`; skips a duplicate key and reports it; unknown kind reported; `Find` is exact on kind and target.
- [ ] Test over the real `Data/phrases.tsv`: zero problems, at least 150 phrases, every field non-empty, at least 3 distinct English meanings.
- [ ] Write about 150 original phrases covering common tiles (mine and place), crafted items, pickups and early enemies.
- [ ] Test that every `target` is a real id: load `tModLoader.dll` in the test project and check `TileID.Search`, `ItemID.Search`, `NPCID.Search`. If the id tables cannot initialise outside the game, do the same check at mod load and log unknown names instead.
- [ ] Commit.

### Task 3: Progress, throttle, quiz builder, turn order

**Produces:**
```csharp
public sealed class Progress {
    public void MarkSeen(string key);                       // first sighting adds it
    public void Record(string key, bool correct);
    public IReadOnlyCollection<string> SeenKeys { get; }
    public (int Right, int Wrong) Score(string key);
    public IEnumerable<(string Key, int Right, int Wrong)> Export();
    public static Progress Import(IEnumerable<(string Key, int Right, int Wrong)> rows, PhraseBook book); // drops unknown keys
}
public sealed class NarrationThrottle {                     // cooldown 20 seconds per phrase
    public bool ShouldNarrate(string key, double nowSeconds);
}
public sealed record Quiz(string PhraseKey, string Hanzi, string Pinyin, string[] Options, int CorrectIndex);
public static class QuizBuilder {
    public const int MinSeen = 3;
    public static Quiz? Build(PhraseBook book, Progress progress, Random rng);
}
public sealed class TurnOrder {
    public int? Next(IReadOnlyList<int> activePlayers);     // round robin by player index; null when empty
}
```
`QuizBuilder.Build` picks among seen phrases, weighting a phrase by `1 + wrong` over `1 + right` so weak phrases come up more. Wrong options come from any phrase in the book whose English differs from the right answer and from each other. Returns null when fewer than `MinSeen` phrases are seen or two distinct wrong meanings cannot be found.

- [ ] Tests (fail first): null below 3 seen; exactly 3 options, all distinct, `Options[CorrectIndex]` equals the phrase's English; a book where another phrase has the same English never yields a duplicate option (run 500 seeds); null when the book has fewer than 3 distinct meanings; `Import` drops unknown keys; throttle allows first, blocks at 19 s, allows at 20 s, and tracks keys separately; `TurnOrder` cycles 0,1,2,0, skips a player who left, returns null for an empty list.
- [ ] Implement, run tests, commit.

### Task 4: Narration in the game

**Files:** `Content/LearnerPlayer.cs`, `Content/ActionTiles.cs`, `Content/ActionItems.cs`, `UI/NarrationLine.cs`, `Systems/LearnUISystem.cs`

- [ ] `LearnerPlayer.Notice(ActionKind kind, string target)`: local player only; looks up the phrase, marks it seen, and if the throttle allows shows `hanzi · pinyin · english` for 4 seconds via `NarrationLine`.
- [ ] Hooks call `Notice` with the id name from `TileID.Search`/`ItemID.Search`/`NPCID.Search`: tile killed (not when `fail` or `effectOnly`), tile placed, item crafted, item picked up, NPC killed by this player.
- [ ] `SaveData`/`LoadData` store `Progress.Export()` as three parallel lists.
- [ ] Verify: mod builds with zero warnings from our code. Manual in-game check listed in the README test list.
- [ ] Commit.

### Task 5: Quizzes, stakes and config in singleplayer

**Files:** `Content/LearnConfig.cs`, `Content/Buffs/*`, `UI/QuizPanel.cs`, `Systems/QuizSystem.cs`

- [ ] `LearnConfig` (server side): `QuizIntervalMinutes` 1 to 30 default 3; `AnswerSeconds` 5 to 60 default 15; `HarshMode` default false.
- [ ] `TeachersPraise`: +4 life regen, +15% move speed, +15% mining speed. `TeachersScolding` (debuff): -15% move speed, -6 defense. Each needs a 32x32 png.
- [ ] `QuizSystem` singleplayer: when the interval has elapsed and it is safe (no boss alive, no hostile NPC within 60 tiles of the player, player alive), build a quiz and open `QuizPanel`. The game is paused while it is open and there is no timer. Find the supported way to pause by reading the tModLoader binary; if none exists, freeze the timer and make the player immune while the panel is open.
- [ ] `QuizPanel`: title `老师 asks`, the hanzi large, three option buttons, keys 1 to 3, the seconds left when a timer is running.
- [ ] `LearnerPlayer.ApplyResult(bool correct)`: add the buff or debuff; in harsh mode a wrong answer removes 25% of `statLifeMax2`, never below 1. Record the result in `Progress` for the answering player only.
- [ ] Verify: builds. Commit.

### Task 6: Shared fate in multiplayer

**Files:** `Net/Packets.cs`, `ChineseTerraria.cs`, `Systems/QuizSystem.cs`

Packets (first byte is the id):
1. `QuizRequest` server to one client: "your turn".
2. `QuizOffer` client to server: phrase key, three options, correct index. Or `QuizDecline` (not enough phrases, enemies near, dead).
3. `QuizShow` server to all: answering player index, hanzi, pinyin, options, seconds.
4. `QuizAnswer` client to server: chosen index.
5. `QuizResult` server to all: answering player index, correct, phrase key, the right English.
6. `QuizCancel` server to all.

- [ ] Server: every interval, if no boss is alive, ask `TurnOrder.Next` and send `QuizRequest`. On decline try the next player once per player, then wait 30 seconds. On offer, broadcast `QuizShow` and start the timer. On answer from the answering player, or timer expiry (wrong), broadcast `QuizResult`. If the answering player becomes inactive, broadcast `QuizCancel`.
- [ ] Client: on `QuizShow` open the panel, read-only unless this client is the answering player. On `QuizResult` every client calls `ApplyResult(correct)` on its own player and prints a chat line with the player's name, the hanzi and the meaning; only the answering client records progress. On `QuizCancel` close the panel.
- [ ] Verify: builds. Commit.

### Task 7: Dictionary

**Files:** `UI/DictionaryPanel.cs`, keybind in `ChineseTerraria.cs`

- [ ] Keybind "Open dictionary", default K, toggles a scrolling list of seen phrases sorted by pinyin: hanzi, pinyin, English, right/wrong counts. Header shows `seen / total`.
- [ ] Verify: builds. Commit.

### Task 8: README and release file

- [ ] `README.md`: what it is, install from the prebuilt `.tmod`, build from source, how to play in each mode, settings, the in-game test checklist, what the mod does not do (no network, no audio), how to add phrases.
- [ ] Build the final `.tmod`, place it at `release/ChineseTerraria.tmod`, run the full test suite, commit and push.
