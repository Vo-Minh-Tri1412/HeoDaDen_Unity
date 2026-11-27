"""Render the Player Foundation one-shots from this source folder with FFmpeg."""
import argparse
from array import array
import hashlib
import json
import math
from pathlib import Path
import random
import subprocess
import wave

RATE = 48000
TAU = math.tau
PEAK_DBFS = -3
FOOTSTEP_PREROLL_TRIM_SECONDS = 0.023
SOURCE = Path(__file__).resolve().parent


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def decode(path):
    return array("f", subprocess.check_output([
        "ffmpeg", "-v", "error", "-i", str(path), "-ac", "1",
        "-ar", str(RATE), "-f", "f32le", "-"
    ]))


def band_noise(randomizer, low, high, count):
    low_weight = 1 - math.exp(-TAU * low / RATE)
    high_weight = 1 - math.exp(-TAU * high / RATE)
    slow = fast = 0
    for _ in range(count):
        sample = randomizer.uniform(-1, 1)
        slow += low_weight * (sample - slow)
        fast += high_weight * (sample - fast)
        yield fast - slow


def crystals(chime):
    duration = 0.43
    count = round(duration * RATE)
    layer = [0.0] * count
    air = band_noise(random.Random(30), 650, 5200, count)
    for i, noise in enumerate(air):
        t = i / RATE
        sweep = (t / duration) ** 0.85 * math.exp(-6 * (t / duration) ** 3)
        tone = math.sin(TAU * (650 * t + 1850 * t * t))
        sparkle = math.sin(TAU * (1220 * t + 4000 * t * t))
        layer[i] = sweep * (0.38 * noise + 0.045 * tone + 0.024 * sparkle)
    at = round(0.119 * RATE)
    for i, sample in enumerate(chime):
        layer[at + i] += 0.72 * sample
    return layer


def bite():
    length = round(0.45 * RATE)
    randomizer = random.Random(31)
    samples = [0.0] * length
    for at, weight, duration in [(0.018, 1, 0.07), (0.149, 0.48, 0.075), (0.273, 0.30, 0.082)]:
        offset = round(at * RATE)
        count = round(duration * RATE)
        crunch = band_noise(randomizer, 510, 5600, count)
        body = band_noise(randomizer, 170, 1250, count)
        for i, (crackle, pulp) in enumerate(zip(crunch, body)):
            t = i / RATE
            attack = min(1, t / 0.003)
            snaps = 0.25 + 0.75 * abs(math.sin(TAU * (78 * t - 215 * t * t))) ** 4
            samples[offset + i] += weight * attack * math.exp(-t * 46) * (2.0 * snaps * crackle + pulp)
    return samples


def sip():
    length = round(0.57 * RATE)
    samples = [0.0] * length
    randomizer = random.Random(32)
    flow = band_noise(randomizer, 160, 2100, length)
    for i, noise in enumerate(flow):
        t = i / RATE
        if 0.026 < t < 0.315:
            progress = (t - 0.026) / 0.289
            envelope = math.sin(math.pi * progress) ** 1.4
            samples[i] = 0.60 * envelope * (0.61 + 0.39 * math.sin(TAU * 22 * t)) * noise
    for at, frequency, weight in [(0.072, 590, 0.14), (0.127, 460, 0.12), (0.228, 525, 0.14),
                                  (0.331, 230, 0.35), (0.375, 160, 0.23)]:
        offset = round(at * RATE)
        for i in range(round(0.095 * RATE)):
            t = i / RATE
            envelope = min(1, t / 0.006) * math.exp(-55 * t)
            phase = TAU * frequency * (t - 2.3 * t * t)
            samples[offset + i] += weight * envelope * (math.sin(phase) + 0.22 * math.sin(2.2 * phase))
    return samples


def write_clip(path, samples):
    samples = list(samples)
    mean = sum(samples) / len(samples)
    fade = round(0.005 * RATE)
    for i, sample in enumerate(samples):
        window = min(1, i / fade, (len(samples) - 1 - i) / fade)
        samples[i] = (sample - mean) * window
    gain = 32767 * 10 ** (PEAK_DBFS / 20) / max(abs(sample) for sample in samples)
    pcm = array("h", (round(sample * gain) for sample in samples))
    with wave.open(str(path), "wb") as clip:
        clip.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        clip.writeframes(pcm.tobytes())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    entries = json.loads((SOURCE / "patch.json").read_text(encoding="utf-8-sig"))
    for entry in entries:
        original = SOURCE / entry["file"]
        if sha256(original) != entry["sha256"]:
            raise ValueError(f"Source checksum mismatch for {original.name}")
        samples = decode(original)
        if entry["cue"] == "ice-cast":
            samples = crystals(samples)
        elif entry["cue"] == "footstep":
            # Keep roughly 5 ms ahead of the measured heel strike for the fade-in.
            samples = samples[round(FOOTSTEP_PREROLL_TRIM_SECONDS * RATE):]
        write_clip(args.output / f'{entry["cue"]}.wav', samples)
    write_clip(args.output / "eat.wav", bite())
    write_clip(args.output / "drink.wav", sip())


if __name__ == "__main__":
    main()

