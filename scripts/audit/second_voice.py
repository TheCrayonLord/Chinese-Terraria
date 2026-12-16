#!/usr/bin/env python3
"""Decide which single words the second voice should say, and write scripts/voice/second-voice-words.txt.

    python3 scripts/audit/second_voice.py MATCHA_DIR VOCODER SENSEVOICE_DIR PARAFORMER_DIR KWS_DIR

Every word is said by the second voice and played to the same three recognisers as the main voice's recording
(whose results are read from docs/audit/heard.tsv, so run audio_audit.py on the main voice first). The second voice
gets a word only where the evidence says it is the better recording:

    * a one-syllable word, if at least two recognisers heard the second voice say exactly that word;
    * a longer word, only if the main voice's recording was graded unclear or mute and the second voice's is not.

The chosen recordings are written straight into ChineseTerraria/Sounds/Words (the second voice is not the same
twice, so the recording that was judged is the one that ships). Everything else stays with the main voice. What the recognisers heard is kept in docs/audit/second-voice-heard.tsv.
"""
import os
import shutil
import sys
import tempfile

import numpy as np

import audio_audit
from common import ROOT, SOUNDS, spoken_lines

sys.path.insert(0, os.path.join(ROOT, "scripts", "voice"))
import generate  # noqa: E402


def main():
    if len(sys.argv) != 6:
        sys.exit(__doc__)
    main_verdict = {}
    for line in open(audio_audit.HEARD, encoding="utf-8"):
        if line.startswith("#"):
            continue
        clip, hanzi, written, sense, para, tones = line.rstrip("\n").split("\t")
        main_verdict[clip] = audio_audit.verdict(clip, audio_audit.parse(written), sense, para, audio_audit.parse(tones))

    work = tempfile.mkdtemp()
    voice = generate.make_word_voice(sys.argv[1], sys.argv[2], work)
    hear = audio_audit.ears(sys.argv[3:])
    chosen, counts = [], {}
    with open(os.path.join(ROOT, "docs", "audit", "second-voice-heard.tsv"), "w", encoding="utf-8") as out:
        out.write("# word recording\tChinese\twritten\tSenseVoice heard\tParaformer heard\ttone recogniser heard"
                  "\tsecond voice\tmain voice\tsaid by\n")
        for folder, name, hanzi, mine in spoken_lines():
            if folder != "Words":
                continue
            clip = folder + "/" + name
            samples, rate = generate.say_word(voice, hanzi)
            wav = os.path.join(work, "w.ogg")
            generate.write_ogg(wav, samples, rate)   # judged as it will ship: after trimming and Vorbis
            sense, para, tones = hear(audio_audit.samples_of(wav))
            new, old = audio_audit.verdict(clip, mine, sense, para, tones), main_verdict[clip]
            heard_right = new in ("good", "tones")
            use = heard_right and (len(mine) == 1 or old in ("unclear", "mute"))
            if use:   # this voice differs a little every time it speaks, so the recording that was judged is the one kept
                chosen.append(hanzi)
                shutil.copyfile(wav, os.path.join(SOUNDS, folder, name + ".ogg"))
            key = (min(len(mine), 3), old in ("good", "tones"), heard_right)
            counts[key] = counts.get(key, 0) + 1
            out.write("\t".join([clip, hanzi, audio_audit.show(mine), sense, para, audio_audit.show(tones), new, old,
                                 "second" if use else "main"]) + "\n")
            out.flush()
    shutil.rmtree(work, ignore_errors=True)

    with open(os.path.join(ROOT, "scripts", "voice", "second-voice-words.txt"), "w", encoding="utf-8") as out:
        out.write("# Words said by the second voice (scripts/audit/second_voice.py writes this file). One word a line.\n")
        out.write("\n".join(chosen) + "\n")
    print(len(chosen), "words go to the second voice")
    for key in sorted(counts):
        print("syllables %s%s  main voice heard right: %-5s  second voice heard right: %-5s  %d"
              % (key[0], "+" if key[0] == 3 else "", key[1], key[2], counts[key]))


if __name__ == "__main__":
    main()
