#!/usr/bin/env python3
"""Try again for the single words whose recording is graded unclear or mute.

    python3 scripts/audit/retake.py MATCHA_DIR VOCODER SENSEVOICE_DIR PARAFORMER_DIR KWS_DIR [takes]

The second voice does not say a word the same way twice. For every word that docs/audit/heard.tsv grades unclear
or mute, it says the word up to [takes] times (12 by default), each take is played to the three recognisers, and
the first take graded good replaces the recording; failing that, the best take does, if it beats what is there.
heard.tsv and scripts/voice/second-voice-words.txt are updated; run audio_audit.py --grade-only afterwards.

Picking the best of several takes with the same recognisers that grade it flatters the grade a little: a take
can pass by luck. It is still a recording two of three recognisers understood, which the old one was not.
"""
import os
import shutil
import sys
import tempfile

import audio_audit
from common import ROOT, SOUNDS, spoken_lines

sys.path.insert(0, os.path.join(ROOT, "scripts", "voice"))
import generate  # noqa: E402

RANK = {"mute": 0, "unclear": 1, "tones": 2, "good": 3}


def main():
    if len(sys.argv) not in (6, 7):
        sys.exit(__doc__)
    takes = int(sys.argv[6]) if len(sys.argv) == 7 else 12
    lines = open(audio_audit.HEARD, encoding="utf-8").read().split("\n")
    grade, at = {}, {}
    for i, line in enumerate(lines):
        if line and not line.startswith("#"):
            clip, hanzi, written, sense, para, tones = line.split("\t")
            grade[clip] = audio_audit.verdict(clip, audio_audit.parse(written), sense, para, audio_audit.parse(tones))
            at[clip] = i

    work = tempfile.mkdtemp()
    voice = generate.make_word_voice(sys.argv[1], sys.argv[2], work)
    hear = audio_audit.ears(sys.argv[3:6])
    second = generate.second_voice_words()
    take_path, best_path = os.path.join(work, "take.ogg"), os.path.join(work, "best.ogg")
    for folder, name, hanzi, mine in spoken_lines():
        clip = folder + "/" + name
        if folder != "Words" or RANK[grade[clip]] >= 2:
            continue
        best = (RANK[grade[clip]], None)
        for take in range(takes):
            samples, rate = generate.say_word(voice, hanzi)
            generate.write_ogg(take_path, samples, rate)
            sense, para, tones = hear(audio_audit.samples_of(take_path))
            rank = RANK[audio_audit.verdict(clip, mine, sense, para, tones)]
            if rank > best[0]:
                best = (rank, (sense, para, tones))
                shutil.copyfile(take_path, best_path)
            if rank == 3:
                break
        if best[1] is None:
            print(hanzi, "stays", grade[clip])
            continue
        shutil.copyfile(best_path, os.path.join(SOUNDS, folder, name + ".ogg"))
        sense, para, tones = best[1]
        lines[at[clip]] = "\t".join([clip, hanzi, audio_audit.show(mine), sense, para, audio_audit.show(tones)])
        second.add(hanzi)
        print(hanzi, grade[clip], "->", [k for k, v in RANK.items() if v == best[0]][0], "after", take + 1, "takes")
    shutil.rmtree(work, ignore_errors=True)

    open(audio_audit.HEARD, "w", encoding="utf-8").write("\n".join(lines))
    order = [row[0] for row in generate.rows("words.tsv")]
    with open(os.path.join(ROOT, "scripts", "voice", "second-voice-words.txt"), "w", encoding="utf-8") as out:
        out.write("# Words said by the second voice (scripts/audit/second_voice.py and retake.py write this file). One word a line.\n")
        out.write("\n".join(w for w in order if w in second) + "\n")


if __name__ == "__main__":
    main()
