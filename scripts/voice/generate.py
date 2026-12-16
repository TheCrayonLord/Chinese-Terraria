#!/usr/bin/env python3
"""Generate the teacher's voice clips: one per phrase in ChineseTerraria/Data/phrases.tsv (Sounds/Phrases),
one per word in words.tsv (Sounds/Words), and one "I did it" sentence per action phrase (Sounds/Sentences).

Voice: Kokoro v1.1 (Apache License 2.0), speaker 45, run locally with sherpa-onnx. Nothing is sent anywhere.

Setup (once):
    pip install sherpa-onnx numpy
    curl -LO https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/kokoro-multi-lang-v1_1.tar.bz2
    tar xjf kokoro-multi-lang-v1_1.tar.bz2
It also needs ffmpeg on the PATH.

Run from the repository root:
    python3 scripts/voice/generate.py path/to/kokoro-multi-lang-v1_1            # only what has no clip yet
    python3 scripts/voice/generate.py path/to/kokoro-multi-lang-v1_1 --all      # everything again

Second voice: Kokoro says one-syllable words badly, so the words listed in second-voice-words.txt are said by
another voice, a Matcha-TTS model trained on the Data Baker corpus (that corpus is for NON-COMMERCIAL use only):
    curl -LO https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/matcha-icefall-zh-baker.tar.bz2
    curl -LO https://github.com/k2-fsa/sherpa-onnx/releases/download/vocoder-models/vocos-22khz-univ.onnx
    python3 scripts/voice/generate.py path/to/kokoro-multi-lang-v1_1 \
        --word-voice=path/to/matcha-icefall-zh-baker --vocoder=path/to/vocos-22khz-univ.onnx
Without --word-voice those words are left as they are. scripts/audit/second_voice.py decides which words are listed.

A clip is named after its phrase, not its text: after changing a phrase's Chinese, delete its clips in Sounds/Phrases
and Sounds/Sentences (or use --all), or the old recording stays.

pronunciation-overrides.txt fixes words the voice's dictionary reads wrongly (for example 种 as zhǒng instead of
zhòng in 种向日葵). Add a line there, in the dictionary's own notation, if you hear a wrong reading.
"""
import os
import shutil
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
DATA = os.path.join(ROOT, "ChineseTerraria", "Data")
SOUNDS = os.path.join(ROOT, "ChineseTerraria", "Sounds")


def rows(name):
    for line in open(os.path.join(DATA, name), encoding="utf-8"):
        line = line.rstrip("\n")
        if line.strip() and not line.lstrip().startswith("#"):
            yield [field.strip() for field in line.split("\t")]


def wanted_clips():
    """{folder: {file name: Chinese text to speak}}"""
    words = [row[0] for row in rows("words.tsv")]
    longest = max(len(w) for w in words)
    known = set(words)

    def split(hanzi):
        parts, i = [], 0
        while i < len(hanzi):
            for n in range(min(longest, len(hanzi) - i), 0, -1):
                if hanzi[i:i + n] in known:
                    parts.append(hanzi[i:i + n])
                    i += n
                    break
            else:
                sys.exit("not in words.tsv: " + hanzi)
        return parts

    phrases, sentences = {}, {}
    for kind, target, hanzi, _pinyin, _english in rows("phrases.tsv"):
        name = kind.lower() + "_" + target
        phrases[name] = hanzi
        parts = split(hanzi)
        if kind.lower() != "event" and len(parts) == 2:
            sentences[name] = "我" + parts[0] + "了" + parts[1]  # "I mined stone"
    return {
        "Phrases": phrases,
        "Words": {"w_" + "_".join("%04X" % ord(c) for c in w): w for w in words},
        "Sentences": sentences,
        # What the teacher says when spoken to: name, when, Chinese, pinyin, English.
        "Greetings": {"g_" + row[0]: row[2] for row in rows("greetings.tsv")},
        # Conversations with the teacher: what she asks (a_) and what the player can say back (r_).
        "Dialogues": {("a_" if row[0] == "ask" else "r_") + row[1]: row[2] for row in rows("dialogues.tsv")},
    }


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


def second_voice_words():
    """The words the second voice says."""
    path = os.path.join(HERE, "second-voice-words.txt")
    if not os.path.exists(path):
        return set()
    return {line.strip() for line in open(path, encoding="utf-8") if line.strip() and not line.startswith("#")}


def word_readings():
    """{word: its syllables as the second voice writes them}: tone as a number, none for the neutral tone, v for ü,
    and a third tone before another third tone written as the second tone it is spoken with."""
    import unicodedata
    marks = {"\u0304": "1", "\u0301": "2", "\u030c": "3", "\u0300": "4"}
    readings = {}
    for row in rows("words.tsv"):
        syllables = []
        for syllable in row[2].split():
            plain, tone = "", ""
            for ch in unicodedata.normalize("NFD", syllable.lower()):
                if ch in marks:
                    tone = marks[ch]
                elif ch == "\u0308":
                    plain = plain[:-1] + "v"
                else:
                    plain += ch
            syllables.append([plain, tone])
        for a, b in zip(syllables, syllables[1:]):
            if a[1] == "3" and b[1] == "3":
                a[1] = "2"
        readings[row[0]] = " ".join(a + t for a, t in syllables)
    return readings


def make_word_voice(model_dir, vocoder, work_dir):
    """The second voice, made to read every word in words.tsv exactly as words.tsv writes it."""
    readings = word_readings()
    lexicon = os.path.join(work_dir, "lexicon.txt")
    with open(lexicon, "w", encoding="utf-8") as out:
        for line in open(os.path.join(model_dir, "lexicon.txt"), encoding="utf-8"):
            if line.split(" ", 1)[0] not in readings:
                out.write(line)
        for word, reading in readings.items():
            out.write(word + " " + reading + "\n")
    config = sherpa_onnx.OfflineTtsConfig(
        model=sherpa_onnx.OfflineTtsModelConfig(
            matcha=sherpa_onnx.OfflineTtsMatchaModelConfig(
                acoustic_model=os.path.join(model_dir, "model-steps-3.onnx"), vocoder=vocoder, lexicon=lexicon,
                tokens=os.path.join(model_dir, "tokens.txt")),
            num_threads=4),
        max_num_sentences=1)
    if not config.validate():
        sys.exit("The second voice's model folder is incomplete: " + model_dir)
    return sherpa_onnx.OfflineTts(config)


def say_word(word_voice, word):
    """One word in the second voice. The full stop makes it end the word as it would end a sentence."""
    audio = word_voice.generate(word + "。", sid=0, speed=SPEED)
    # At the same peak this voice sounds about 2 dB louder than the main one, so it is turned down to match.
    return tidy(audio.samples, audio.sample_rate) * 0.79, audio.sample_rate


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
        subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-i", wav, "-ar", "24000", "-c:a", "libvorbis", "-q:a", "1",
                        "-map_metadata", "-1", "-fflags", "+bitexact", path], check=True)
    finally:
        os.unlink(wav)


def option(name):
    return next((a.split("=", 1)[1] for a in sys.argv[1:] if a.startswith(name + "=")), None)


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    if len(args) != 1:
        sys.exit(__doc__)
    everything = "--all" in sys.argv
    tts = make_tts(args[0])
    second = second_voice_words()
    work_dir = tempfile.mkdtemp()
    word_voice = make_word_voice(option("--word-voice"), option("--vocoder"), work_dir) if option("--word-voice") else None

    for folder, wanted in wanted_clips().items():
        out = os.path.join(SOUNDS, folder)
        os.makedirs(out, exist_ok=True)
        made = skipped = 0
        for name, hanzi in wanted.items():
            path = os.path.join(out, name + ".ogg")
            if os.path.exists(path) and not everything:
                continue
            if folder == "Words" and hanzi in second:
                if word_voice is None:
                    skipped += 1
                    continue
                samples, rate = say_word(word_voice, hanzi)
            else:
                audio = tts.generate(hanzi, sid=SPEAKER, speed=SPEED)
                samples, rate = tidy(audio.samples, audio.sample_rate), audio.sample_rate
            write_ogg(path, samples, rate)
            made += 1
        if skipped:
            print(f"{folder}: {skipped} words belong to the second voice and were left alone (no --word-voice given)")

        removed = 0
        for file in os.listdir(out):
            if file.endswith(".ogg") and file[:-4] not in wanted:
                os.remove(os.path.join(out, file))
                removed += 1
        print(f"{folder}: {made} clips made, {removed} old clips removed, {len(wanted)} in total", flush=True)
    shutil.rmtree(work_dir, ignore_errors=True)


if __name__ == "__main__":
    main()
