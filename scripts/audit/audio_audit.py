#!/usr/bin/env python3
"""Play every recording back to three open-source speech recognisers and grade it.

    pip install sherpa-onnx numpy pypinyin        (ffmpeg on the PATH)
    python3 scripts/audit/audio_audit.py SENSEVOICE_DIR PARAFORMER_DIR KWS_DIR
    python3 scripts/audit/audio_audit.py --grade-only      # grade again from docs/audit/heard.tsv

The recognisers (all from https://github.com/k2-fsa/sherpa-onnx/releases):
    asr-models/sherpa-onnx-sense-voice-zh-en-ja-ko-yue-2024-07-17    characters
    asr-models/sherpa-onnx-paraformer-zh-small-2024-03-09            characters
    kws-models/sherpa-onnx-kws-zipformer-wenetspeech-3.3M-2024-01-01 pinyin with tones

It writes docs/audit/heard.tsv (what each recogniser heard, for every recording) and
ChineseTerraria/Data/clip-audit.tsv (the recordings the mod should be careful with):

    tones    two or three recognisers heard the right syllables, but the tone recogniser did not confirm the
             tones. Not proof of a mistake (it confirms only about half of all phrases, with any voice), but
             such a recording is not used for the tone-listening question.
    unclear  fewer than two recognisers heard exactly what is written. Not used for any listening question.
    mute     a word of one or two syllables that no recogniser could find in the recording at all. Not played.
"""
import os
import re
import subprocess
import sys

from common import DATA, ROOT, SOUNDS, spoken_lines

from pypinyin import lazy_pinyin

HEARD = os.path.join(ROOT, "docs", "audit", "heard.tsv")
INITIALS = ["zh", "ch", "sh", "b", "p", "m", "f", "d", "t", "n", "l", "g", "k", "h", "j", "q", "x", "r", "z", "c", "s", "y", "w"]


def show(syl):
    return " ".join(a + str(t) for a, t in syl)


def parse(text):
    return [(s[:-1], int(s[-1])) for s in text.split()]


def listen(dirs):
    import numpy as np
    import sherpa_onnx
    from common import num
    sense, para, kws = dirs
    sv = sherpa_onnx.OfflineRecognizer.from_sense_voice(
        model=sense + "/model.onnx", tokens=sense + "/tokens.txt", num_threads=4, use_itn=False, language="zh")
    pf = sherpa_onnx.OfflineRecognizer.from_paraformer(
        paraformer=para + "/model.int8.onnx", tokens=para + "/tokens.txt", num_threads=4)
    name = "epoch-12-avg-2-chunk-16-left-64.onnx"
    kw = sherpa_onnx.OnlineRecognizer.from_transducer(
        tokens=kws + "/tokens.txt", encoder=kws + "/encoder-" + name, decoder=kws + "/decoder-" + name,
        joiner=kws + "/joiner-" + name, num_threads=4, sample_rate=16000, feature_dim=80,
        decoding_method="modified_beam_search")

    def characters(recogniser, samples):
        stream = recogniser.create_stream()
        stream.accept_waveform(16000, samples)
        recogniser.decode_stream(stream)
        return re.sub(r"[^一-鿿]", "", stream.result.text)

    def toned(samples):
        stream = kw.create_stream()
        quiet = np.zeros(4800, dtype=np.float32)
        stream.accept_waveform(16000, np.concatenate([quiet, samples, quiet, quiet, quiet]))
        stream.input_finished()
        while kw.is_ready(stream):
            kw.decode_stream(stream)
        out, initial = [], ""
        for token in kw.get_result_all(stream).tokens:   # an initial, then a final that carries the tone
            if token in INITIALS:
                initial = token
            elif re.search("[aeiouü]", num(token)[0].replace("v", "ü")):
                out.append(num(initial + token))
                initial = ""
        return out

    os.makedirs(os.path.dirname(HEARD), exist_ok=True)
    with open(HEARD, "w", encoding="utf-8") as out:
        out.write("# recording\tChinese\twritten\tSenseVoice heard\tParaformer heard\ttone recogniser heard\n")
        for folder, name, hanzi, mine in spoken_lines():
            raw = subprocess.run(["ffmpeg", "-loglevel", "error", "-i", os.path.join(SOUNDS, folder, name + ".ogg"),
                                  "-f", "f32le", "-ac", "1", "-ar", "16000", "-"], capture_output=True, check=True).stdout
            samples = np.frombuffer(raw, dtype=np.float32)
            out.write("\t".join([folder + "/" + name, hanzi, show(mine), characters(sv, samples),
                                 characters(pf, samples), show(toned(samples))]) + "\n")
            out.flush()


def grade():
    def plain(characters):
        return [s.replace("ü", "v") for s in lazy_pinyin(characters)]

    def inside(heard, wanted):
        return any(heard[i:i + len(wanted)] == wanted for i in range(len(heard) - len(wanted) + 1))

    counts, listed = {}, []
    for line in open(HEARD, encoding="utf-8"):
        if line.startswith("#"):
            continue
        clip, hanzi, written, sense, para, tones = line.rstrip("\n").split("\t")
        mine, heard = parse(written), parse(tones)
        wanted = [a for a, _ in mine]
        versions = [plain(sense), plain(para), [a for a, _ in heard]]
        if "nar" in wanted:   # 哪儿 is one syllable; the recognisers write it as two
            versions = [" ".join(v).replace("na er", "nar").split() for v in versions]
        exact = sum(v == wanted for v in versions)
        tones_ok = versions[2] == wanted and all(
            t == u or 5 in (t, u) or (u == 3 and t == 2 and i + 1 < len(mine) and mine[i + 1][1] == 3)
            for i, ((_, t), (_, u)) in enumerate(zip(heard, mine)))
        is_word = clip.startswith("Words/")
        if is_word and len(wanted) <= 2 and not any(inside(v, wanted) for v in versions):
            result = "mute"
        elif exact < 2:
            result = "unclear"
        elif not tones_ok:
            result = "tones"
        else:
            result = "good"
        key = (clip.split("/")[0], result)
        counts[key] = counts.get(key, 0) + 1
        if result != "good":
            listed.append((clip, result, hanzi))
    with open(os.path.join(DATA, "clip-audit.tsv"), "w", encoding="utf-8") as out:
        out.write("# Recordings the audio audit found doubtful (scripts/audit/audio_audit.py writes this file; see docs/audit).\n"
                  "# Tab separated: the recording, then tones (not used for tone listening), unclear (not used for any\n"
                  "# listening question) or mute (not played). The Chinese is only there for the reader.\n")
        for clip, result, hanzi in listed:
            out.write(f"{clip}\t{result}\t{hanzi}\n")
    for key in sorted(counts):
        print(key[0], key[1], counts[key])


if __name__ == "__main__":
    if "--grade-only" not in sys.argv:
        if len(sys.argv) != 4:
            sys.exit(__doc__)
        listen(sys.argv[1:])
    grade()
