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

## Addendum: version 0.3 (the improvement list)

The user asked for a list of improvements, confirmed the language is Mandarin (not Cantonese), and then asked
for every item that needs no playtesting or outside person to be done. What changed:

- **Words.** `Data/words.tsv` lists every word; each phrase must split into them (an action phrase is exactly
  verb + thing). Words are learned and quizzed alongside phrases, and shown under a phrase the first time.
- **Sentences.** Nine fixed patterns in `Core/Sentences.cs` wrap a verb + thing phrase. The past pattern is used
  for narration once a phrase has been answered right, and has voice clips; the others appear in quizzes only.
- **Quiz kinds.** Meaning, Reverse, Listening, Pinyin, Tone, Sentence. Wrong answers come from the same group.
- **Spaced repetition and ranks.** Boxes 0 to 5 with review after 2, 2, 4, 10, 30, 90 quizzes; box 3 is
  "mastered"; a mastered item answered wrong drops to box 2; 12 unmastered items in rotation; reviews take at
  most every other quiz. Ranks at 8, 25 and 80 items ever mastered open the harder kinds and are never lost.
  (A simulated learner who is right 70% of the time reaches the top rank; the first tuning did not allow that.)
- **More actions.** talk, fish, use, buy, sell, enter (biomes), event (day, night, rain, blood moon, eclipse,
  death, respawn, sleep). 428 phrases.
- **Exact mining.** The mod wraps the player's own digging and cutting code instead of guessing by distance.
- **Multiplayer.** A question travels as kind + item + variant + options; the server derives the right answer
  from its own book and rejects anything else. New server setting: Softened penalty (only the answerer is
  scolded).
- **Rewards and looks.** Streak-scaled praise, streak and rank messages, framed panels, a teacher portrait,
  dictionary tabs, sorting and a rank progress bar.

Still open, because they need a person: playing it, a native speaker's review of text and voice, and publishing
on the Steam Workshop. Decided against: a town NPC (a large feature of its own) and typed search in the
dictionary (sorting and tabs cover the need without text input handling that cannot be tested here).

## Addendum: version 0.4 (second improvement round)

The user asked for a second list of improvements to be drawn up and done, ending with a test that everything
works. Added: a practice key (a private question with no stakes), an explanation with every answer (meaning and
word breakdown), pinyin coloured by tone, an option to hide English for mastered phrases, a welcome message,
overall accuracy in the dictionary, and a stricter "cut grass" fallback. The multiplayer referee and the message
format moved into `Core` (`Referee.cs`, `Wire.cs`) so they run in tests, and `SessionTests.cs` plays a long
simulated multiplayer session over the real data. That test found that the referee kept passing the turn after
a boss appeared mid-round; it now stops.

## Addendum: version 0.5 (numbers, more content, search, smaller download)

The user asked for four items from the next list, and for sketches of a teacher NPC (in `docs/teacher-designs/`;
the NPC itself waits for a design to be chosen).

- **Numbers and counter words.** `words.tsv` gained an optional sixth column, the counter (measure) word of a
  thing, and the groups `measure` and `number`. `Core/Counting.cs` writes 1 to 9999 as they are said before a
  counter (两 for two, 零 for a skipped place) and builds verb + number + counter + thing. Stacks picked up or
  crafted are narrated that way and spoken word by word from the existing word clips, so no new kind of
  recording is needed. A seventh quiz kind, Counter, asks which counter goes with a thing.
- **More content.** New actions `wear` (armour and accessory slots are watched) and `ride` (mounts; every
  minecart counts as one, every horse as one), plus harder enemies and hardmode materials. 499 phrases, 515
  words.
- **Dictionary search.** Reverses the earlier decision against typed search: a search box matching English,
  characters or toneless pinyin. It uses the game's own text input, and remains untested in a real client.
- **Smaller download.** Clips are encoded at a lower Vorbis quality. Each clip is so short that the fixed
  header of an Ogg file is most of it, so the saving is about a quarter per clip, not the half first hoped for.

## Addendum: version 0.6 (the teacher NPC)

The user chose sketch A or B; A (the scholar in the red robe) was built, and B can replace it by changing
`scripts/art/teacher.py`. `Content/NPCs/Laoshi.cs` is a town NPC who arrives once a player has met ten phrases.
Progress lives with the player, which a server never sees, so the player's game tells the server once (the one
new message, with nothing in it) and the world remembers. She greets the player with a line from
`Data/greetings.tsv`, spoken aloud; her first button gives a practice question, her second opens a shop with a
Pocket Dictionary, a Quiz Bell and Praise Scrolls. Talking to her is itself a phrase (问老师). Her art is drawn
by a script in the same blocky style as the sketches; it follows the Merchant's 25-frame layout.

## Addendum: version 0.7 (character recognition and the daily lesson)

Chosen by the user from the next list, because both can be tested without the game.

- **Character question.** `Core/LookAlikes.cs` lists, for about 500 of the characters the mod teaches, a few
  common characters they are easily mistaken for. The eighth quiz kind shows a word's meaning and pinyin and
  offers the word with one character swapped for a look-alike. Words only, from Scholar, and only where three
  wrong spellings can be made, so there are always four choices.
- **Daily lesson.** `Core/Lesson.cs` plans five questions on the learner's weakest items (lowest box, then most
  wrong answers). The teacher offers it once per calendar day; it runs as a chain of practice questions, so
  it is private in multiplayer and costs nothing. Four right earns praise, five a Praise Scroll too.

## Addendum: version 0.8 (a path and conversations)

Chosen by the user from the next list.

- **The teacher's path.** `Data/goals.tsv` lists twelve stages of about five phrases each, in the order a
  normal game meets them, with alternatives where worlds differ. A stage is done when each of its phrases has
  been met, so it needs no state of its own beyond how many stages have been rewarded (`Core/Goals.cs`). The
  teacher names the next thing to try; the dictionary has a Path view; each stage earns a Praise Scroll.
- **Conversations.** `Data/dialogues.tsv` holds replies the player can give and lines the teacher says, each
  naming its fitting reply and three that do not fit. A conversation is shown in the quiz panel as the player's
  own practice question (`QuizKind.Dialogue`, never sent between players) and does not touch any word's score.
  It replaces "Quiz me" on the teacher's first button; a practice question is still on the practice key and the
  Quiz Bell.

## Addendum: version 0.9 (closing gaps, and tones by ear)

Chosen from the next list; the user said to keep going.

- **Look-alike enemies.** `Core/Variants.cs` maps the game's variant enemies (zombies, demon eyes, skeletons,
  slimes, hornets, bunnies, bats) to the plain one the book has a phrase for. It is only tried when the exact
  name has no phrase of its own. Tin, lead, tungsten and platinum armour got phrases and words, and count for
  the armour stage of the path.
- **Conversations that are not echoes.** The four exchanges answered by repeating the teacher (hello, goodbye,
  good morning, good evening) are gone; seven that need understanding replace them. 19 exchanges, 24 replies.
- **Tone listening** (`QuizKind.HearTones`, appended so the numbers sent between players do not move). The clip
  is played with nothing shown and the choices are the right pinyin and three that are exactly one tone off.
  Asked from Scholar, for something answered right before, with sound on and a recording present. Left out
  where the written tones are not the spoken ones (一, 不, two third tones in a row), for ü, for single
  syllables (the synthetic voice is least dependable there) and above four syllables.

## Addendum: version 0.9.1 (the audit)

The user asked for a complete audit of the audio and the translations against open-source references. The
method, the findings and what was changed are in `docs/audit/README.md`. What it added to the design:

- **Spoken tones for 一 and 不.** One rule everywhere (written as said inside a word or phrase), enforced by a
  test. `QuizFacts.OneBefore` gives 一 its tone before a counter word; `Counting` writes yìbǎi and yìqiān.
- **A clip-quality list.** `Data/clip-audit.tsv`, written by `scripts/audit/audio_audit.py`, grades each
  recording from what three speech recognisers heard. `Core/ClipAudit.cs` reads it: a "mute" recording is never
  played, an "unclear" one is never asked about by ear, and tone listening needs a recording whose tones were
  confirmed. `QuizSettings.CanAskByEar` is the one place that decides. Regenerate the list whenever recordings
  change.
- **Left for the owner:** whether short single words should be spoken by another voice (see the audit's last
  section).

