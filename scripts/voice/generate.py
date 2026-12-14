#!/usr/bin/env python3
"""Generate the teacher's voice clips, one per phrase in ChineseTerraria/Data/phrases.tsv.

Voice: Kokoro v1.1 (Apache License 2.0), speaker 45, run locally with sherpa-onnx. Nothing is sent anywhere.

Setup (once):
    pip install sherpa-onnx numpy
    curl -LO https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/kokoro-multi-lang-v1_1.tar.bz2
    tar xjf kokoro-multi-lang-v1_1.tar.bz2
It also needs ffmpeg on the PATH.

Run from the repository root:
    python3 scripts/voice/generate.py path/to/kokoro-multi-lang-v1_1            # only phrases without a clip
    python3 scripts/voice/generate.py path/to/kokoro-multi-lang-v1_1 --all      # every phrase again

pronunciation-overrides.txt fixes words the voice's dictionary reads wrongly (for example 种 as zhǒng instead of
zhòng in 种向日葵). Add a line there, in the dictionary's own notation, if you hear a wrong reading.
"""
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np
import sherpa_onnx

SPEAKER = 45
SPEED = 1.0
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
TSV = os.path.join(ROOT, "ChineseTerraria", "Data", "phrases.tsv")
OUT = os.path.join(ROOT, "ChineseTerraria", "Sounds", "Phrases")


def phrases():
    for line in open(TSV, encoding="utf-8"):
        line = line.rstrip("\n")
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        kind, target, hanzi, _pinyin, _english = line.split("\t")
        yield kind.strip().lower() + "_" + target.strip(), hanzi.strip()


def make_tts(model_dir):
    lexicons = [os.path.join(model_dir, "lexicon-us-en.txt"), os.path.join(model_dir, "lexicon-zh.txt"),
                os.path.join(HERE, "pronunciation-overrides.txt")]  # the last file wins
    config = sherpa_onnx.OfflineTtsConfig(
        model=sherpa_onnx.OfflineTtsModelConfig(
            kokoro=sherpa_onnx.OfflineTtsKokoroModelConfig(
                model=os.path.join(model_dir, "model.onnx"),
                voices=os.path.join(model_dir, "voices.bin"),
                tokens=os.path.join(model_dir, "tokens.txt"),
                data_dir=os.path.join(model_dir, "espeak-ng-data"),
                lexicon=",".join(lexicons)),
            num_threads=4),
        max_num_sentences=1)
    if not config.validate():
        sys.exit("The voice model folder is incomplete: " + model_dir)
    return sherpa_onnx.OfflineTts(config)


def tidy(samples, rate):
    """Trim silence, leave a short pause at each end, and bring every clip to the same loudness."""
    samples = np.asarray(samples, dtype=np.float32)
    loud = np.flatnonzero(np.abs(samples) > 0.01)
    if len(loud):
        samples = samples[max(0, loud[0] - rate // 20):loud[-1] + rate // 8]
    peak = float(np.max(np.abs(samples))) if len(samples) else 0.0
    if peak > 0:
        samples = samples * (0.85 / peak)
    return samples


def write_ogg(path, samples, rate):
    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as tmp:
        wav = tmp.name
    try:
        with wave.open(wav, "wb") as w:
            w.setnchannels(1)
            w.setsampwidth(2)
            w.setframerate(rate)
            w.writeframes((np.clip(samples, -1, 1) * 32767).astype("<i2").tobytes())
        subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-i", wav, "-c:a", "libvorbis", "-q:a", "4",
                        "-map_metadata", "-1", "-fflags", "+bitexact", path], check=True)
    finally:
        os.unlink(wav)


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    if len(args) != 1:
        sys.exit(__doc__)
    everything = "--all" in sys.argv
    os.makedirs(OUT, exist_ok=True)
    tts = make_tts(args[0])

    wanted = dict(phrases())
    made = 0
    for name, hanzi in wanted.items():
        path = os.path.join(OUT, name + ".ogg")
        if os.path.exists(path) and not everything:
            continue
        audio = tts.generate(hanzi, sid=SPEAKER, speed=SPEED)
        write_ogg(path, tidy(audio.samples, audio.sample_rate), audio.sample_rate)
        made += 1

    removed = 0
    for file in os.listdir(OUT):
        if file.endswith(".ogg") and file[:-4] not in wanted:
            os.remove(os.path.join(OUT, file))
            removed += 1
    print(f"{made} clips made, {removed} old clips removed, {len(wanted)} phrases in total")


if __name__ == "__main__":
    main()
