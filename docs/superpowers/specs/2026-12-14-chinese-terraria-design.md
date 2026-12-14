# Chinese Terraria: design

Date: 2026-12-14

## Intent

A Terraria mod that teaches Mandarin Chinese through what the player does in the game. It is for a small group
who want to learn together while playing, so it must stay fun to play and never feel like homework.

## Goals

- Narrate the player's actions in Chinese, with pinyin and English.
- Quiz the player on phrases they have already seen, with real stakes in the game.
- Work alone (singleplayer) and with friends (multiplayer, shared fate).
- Keep every line of code and every phrase our own, in this repository.

## Non-goals (first version)

- Spoken audio, speech recognition and typed answers.
- Languages other than Mandarin (Simplified characters).
- More than about 150 phrases.

## Anti-goals

- Copying code, phrases, screens or characters from any other language-learning mod.
- Any network access, downloads or launching of other programs. The mod only talks to the Terraria server it is
  already connected to.
- Quizzes that kill the player unfairly: no quiz may open while enemies or a boss are near.

## Approaches considered

1. **A tModLoader mod (chosen).** tModLoader is the official, free mod platform for Terraria. Mods are C# and get
   hooks for tiles, items, NPCs, UI, buffs, saving and networking. It is the only route that needs no changes to
   the game itself.
2. **A server-side plugin (TShock).** Works for unmodded clients, but can only use chat for questions, cannot draw
   a quiz panel or a dictionary, and does nothing in singleplayer.
3. **A companion app outside the game.** No modding needed, but it cannot see what the player does, which is the
   whole idea.

Multiplayer behaviour was the user's choice between "each on their own", "shared fate" and "race". They picked
**shared fate**.

## Behaviour

### Narration

When the player mines a tile, places a tile, crafts an item, picks up an item or kills an enemy that has a phrase,
a line appears near the bottom of the screen for a few seconds:

    挖石头 · wā shítou · mine stone

The phrase is recorded as "seen" for that character. The same phrase is not narrated again for a short cooldown,
so mining a tunnel does not spam the screen. Each player sees only their own narration.

### Quizzes

A quiz shows a Chinese phrase and three English answers, one of them right. The wrong answers are drawn from
other phrases. Answer with the mouse or keys 1 to 3.

    ┌ 老师 asks ────────────────┐
    │  挖石头                   │
    │  [1] chop a tree          │
    │  [2] mine stone           │
    │  [3] place a torch        │
    │              12s left     │
    └───────────────────────────┘

A quiz is due every few minutes (configurable, default 3), needs at least 3 seen phrases, and waits until no
hostile enemy is near and no boss is alive.

**Singleplayer.** The game pauses while the panel is open. There is no timer.

**Multiplayer (shared fate).** The server runs the quiz. It picks one player in turn and asks them a phrase that
player has seen. Everyone sees the question, but only the chosen player can answer. The game does not pause and
there is a 15 second timer; running out counts as wrong. The result applies to every player on the server:
everyone gets the buff or everyone gets the penalty, and a chat line says who answered and what the phrase means.

### Stakes

- Right: a "Teacher's Praise" buff for 2 minutes (life regeneration, movement speed, mining speed).
- Wrong: a "Teacher's Scolding" debuff for 1 minute (slower movement, lower defense).
- Harsh mode (config, off by default): a wrong answer also costs 25% of maximum life, never below 1.

### Dictionary

A key (default K) opens a scrolling list of every phrase this character has seen, with Chinese, pinyin, English
and how many times it was answered right and wrong. Saved with the character.

## Constraints

- Terraria cannot be run in the development environment. The mod is compiled against tModLoader there, and the
  pure logic (phrase choice, quiz building, shared-fate turn order) is unit tested without the game. Everything
  on screen needs a manual test in the game.
- Chinese text must draw while the game language is English. If Terraria's default font cannot draw it, the mod
  must ship an open-licensed Chinese font.

## Left to the builder

- Exact buff numbers, colours and panel size.
- The phrase list itself, as long as each phrase maps to a real in-game action and has correct pinyin.
- How phrases are stored (a data file in the mod is expected).

## Addendum: voice (added after the first version)

The user asked for audio using an open-source voice. Each phrase has one clip in `Sounds/Phrases`, generated
locally with the Kokoro v1.1 model (Apache License 2.0). The teacher speaks on narration, when a quiz question
appears, and when the answer is revealed; a dictionary row speaks when clicked. Each player has a client-side
on/off and volume setting. "Spoken audio" is therefore no longer a non-goal; speech recognition still is.
