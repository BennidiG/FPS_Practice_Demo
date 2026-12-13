#!/usr/bin/env python3
"""Generate quiet mechanical/footstep WAVs and Unity AudioImporter metadata.

Run from any working directory with Python 3:
    python Tools/generate_mechanical_audio.py

The synthesis is deterministic and uses only the Python standard library.
Only the four explicit WAV files and their four explicit .meta files are written.
Every WAV is mono, 16-bit PCM at 44,100 Hz with conservative peak headroom.
"""

import math
from pathlib import Path
import random
import struct
import wave

SAMPLE_RATE = 44100
TAU = 2.0 * math.pi
PROJECT_ROOT = Path(__file__).resolve().parents[1]
OUTPUT_DIR = PROJECT_ROOT / "Assets" / "Audio"

# Fixed, asset-specific GUIDs keep imports and references stable across rebuilds.
GUIDS = {
    "ShellDrop.wav": "4c9b6d28e7134a64b1f0c92d7a3e5b18",
    "ReloadInsert.wav": "9a2e4c716bd84f0f8c3d5a91e6247b30",
    "ReloadCharge.wav": "c75a1e9342f84c60a3d9b2856e714f0c",
    "Footstep.wav": "28f6a04c9d3e4b719c5e82a61f704d3b",
}

# Match the project's Unity 2021 AudioImporter serialization. Authored levels
# are preserved (normalize: 0), and short effects are decompressed on load.
AUDIO_META = """fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 6
  defaultSettings:
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 0
    quality: 1
    conversionMode: 0
  platformSettingOverrides: {{}}
  forceToMono: 1
  normalize: 0
  preloadAudioData: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""


def lowpass(samples, cutoff):
    """One-pole low-pass filter for subdued, non-fatiguing noise spectra."""
    alpha = 1.0 - math.exp(-TAU * cutoff / SAMPLE_RATE)
    result = []
    previous = 0.0
    for sample in samples:
        previous += alpha * (sample - previous)
        result.append(previous)
    return result


def highpass(samples, cutoff):
    low = lowpass(samples, cutoff)
    return [sample - low_sample for sample, low_sample in zip(samples, low)]


def bandpass(samples, low_cutoff, high_cutoff):
    return highpass(lowpass(samples, high_cutoff), low_cutoff)


def envelope(time, attack, decay):
    if time < 0.0:
        return 0.0
    return (1.0 - math.exp(-time / attack)) * math.exp(-time / decay)


def add_click(samples, noise, start, strength, modes, noise_gain=0.45):
    """Add a noise transient and damped, inharmonic metal/resonator modes."""
    first = max(0, int(round(start * SAMPLE_RATE)))
    for index in range(first, len(samples)):
        time = index / SAMPLE_RATE - start
        attack = 1.0 - math.exp(-time / 0.00032)
        click = noise_gain * noise[index] * envelope(time, 0.00018, 0.0048)
        for frequency, amplitude, decay in modes:
            click += (amplitude * math.sin(TAU * frequency * time)
                      * math.exp(-time / decay) * attack)
        samples[index] += strength * click


def add_room(samples, taps, cutoff=2500.0):
    """Very short, restrained indoor reflections without a lingering tail."""
    result = list(samples)
    reflected = lowpass(samples, cutoff)
    for delay_seconds, gain in taps:
        delay = int(round(delay_seconds * SAMPLE_RATE))
        for index in range(delay, len(result)):
            result[index] += gain * reflected[index - delay]
    return result


def finish(samples, target_peak):
    """Remove subsonic DC, fade the tail, and set a safe conservative peak."""
    result = highpass(samples, 25.0)
    fade_length = min(int(round(0.012 * SAMPLE_RATE)), len(result) // 4)
    for offset in range(fade_length):
        index = len(result) - fade_length + offset
        result[index] *= 0.5 + 0.5 * math.cos(
            math.pi * (offset + 1) / fade_length)
    result[-1] = 0.0

    peak = max(abs(sample) for sample in result)
    if peak == 0.0:
        raise ValueError("Cannot normalize a silent sound")
    scale = target_peak / peak
    return [sample * scale for sample in result]


def make_shell_drop():
    """Several very light brass impacts and rapidly diminishing floor bounces."""
    duration = 0.60
    count = int(round(duration * SAMPLE_RATE))
    rng = random.Random(8101)
    white = [rng.uniform(-1.0, 1.0) for _ in range(count)]
    brass_noise = bandpass(white, 700.0, 7200.0)
    samples = [0.0] * count

    # The first ting is clearest; later contacts are smaller, duller and closer.
    bounces = (
        (0.008, 0.82, 1.000),
        (0.071, 0.61, 0.982),
        (0.142, 0.45, 1.021),
        (0.224, 0.32, 0.963),
        (0.315, 0.22, 1.036),
        (0.409, 0.14, 0.991),
    )
    for start, strength, pitch in bounces:
        modes = (
            (218.0 * pitch, 0.10, 0.030),
            (1737.0 * pitch, 0.46, 0.041),
            (2861.0 * pitch, 0.30, 0.030),
            (4379.0 * pitch, 0.16, 0.020),
            (6187.0 * pitch, 0.07, 0.012),
        )
        add_click(samples, brass_noise, start, strength, modes, noise_gain=0.30)

    samples = add_room(samples, ((0.019, 0.035), (0.041, 0.015)), cutoff=3600.0)
    return finish(samples, 0.12)


def make_reload_insert():
    """A short magazine push followed by a positive spring-latch seat."""
    duration = 0.25
    count = int(round(duration * SAMPLE_RATE))
    rng = random.Random(8202)
    white = [rng.uniform(-1.0, 1.0) for _ in range(count)]
    slide_noise = bandpass(white, 220.0, 3600.0)
    latch_noise = bandpass(white, 160.0, 5100.0)
    samples = [0.0] * count

    slide_duration = 0.074
    for index in range(count):
        time = index / SAMPLE_RATE
        if time < slide_duration:
            gate = math.sin(math.pi * time / slide_duration) ** 1.25
            texture = 0.72 + 0.28 * math.sin(TAU * 61.0 * time) ** 2
            samples[index] = 0.24 * slide_noise[index] * gate * texture

    add_click(samples, latch_noise, 0.076, 0.92, (
        (176.0, 0.58, 0.048),
        (593.0, 0.52, 0.031),
        (1287.0, 0.25, 0.018),
        (2461.0, 0.10, 0.010),
    ), noise_gain=0.54)
    add_click(samples, latch_noise, 0.116, 0.31, (
        (742.0, 0.42, 0.019),
        (1783.0, 0.24, 0.012),
        (3191.0, 0.09, 0.008),
    ), noise_gain=0.34)

    samples = add_room(samples, ((0.027, 0.025),))
    return finish(samples, 0.22)


def make_reload_charge():
    """Rearward bolt travel, rear catch, forward travel and a firm chamber lock."""
    duration = 0.54
    count = int(round(duration * SAMPLE_RATE))
    rng = random.Random(8303)
    white = [rng.uniform(-1.0, 1.0) for _ in range(count)]
    rail_noise = bandpass(white, 180.0, 3900.0)
    clack_noise = bandpass(white, 120.0, 4900.0)
    samples = [0.0] * count

    def add_slide(start, end, gain, phase_offset):
        length = end - start
        for index in range(int(math.ceil(start * SAMPLE_RATE)),
                           min(count, int(math.ceil(end * SAMPLE_RATE)))):
            time = index / SAMPLE_RATE
            local = time - start
            gate = math.sin(math.pi * local / length) ** 0.85
            rasp = 0.62 + 0.38 * math.sin(TAU * 43.0 * local + phase_offset) ** 2
            rail = gain * rail_noise[index] * gate * rasp
            rail += 0.055 * math.sin(TAU * 112.0 * local) * gate
            samples[index] += rail

    add_click(samples, clack_noise, 0.008, 0.29, (
        (318.0, 0.42, 0.023),
        (1120.0, 0.25, 0.014),
    ), noise_gain=0.40)
    add_slide(0.020, 0.174, 0.49, 0.0)
    add_click(samples, clack_noise, 0.171, 0.55, (
        (143.0, 0.49, 0.044),
        (517.0, 0.44, 0.029),
        (1397.0, 0.18, 0.015),
    ), noise_gain=0.47)
    add_click(samples, clack_noise, 0.215, 0.22, (
        (681.0, 0.37, 0.019),
        (1831.0, 0.16, 0.010),
    ), noise_gain=0.30)
    add_slide(0.224, 0.386, 0.57, 1.7)
    add_click(samples, clack_noise, 0.383, 0.92, (
        (121.0, 0.55, 0.059),
        (391.0, 0.61, 0.042),
        (947.0, 0.36, 0.025),
        (2113.0, 0.15, 0.013),
    ), noise_gain=0.59)
    add_click(samples, clack_noise, 0.407, 0.20, (
        (884.0, 0.30, 0.017),
        (2279.0, 0.13, 0.009),
    ), noise_gain=0.24)

    samples = add_room(samples, ((0.031, 0.030), (0.057, 0.012)))
    return finish(samples, 0.24)


def make_footstep():
    """A low, short boot sole thud with a restrained toe/contact texture."""
    duration = 0.18
    count = int(round(duration * SAMPLE_RATE))
    rng = random.Random(8404)
    white = [rng.uniform(-1.0, 1.0) for _ in range(count)]
    body_noise = lowpass(white, 720.0)
    grit_noise = bandpass(white, 240.0, 2100.0)
    samples = []
    phase = 0.0

    for index in range(count):
        time = index / SAMPLE_RATE
        frequency = 57.0 + 52.0 * math.exp(-time / 0.025)
        phase += TAU * frequency / SAMPLE_RATE
        heel = 0.84 * math.sin(phase) * envelope(time, 0.00075, 0.048)
        heel += 0.33 * math.sin(TAU * 46.0 * time) * envelope(time, 0.0011, 0.057)
        contact = 0.74 * body_noise[index] * envelope(time, 0.00035, 0.018)
        grit = 0.18 * grit_noise[index] * envelope(time, 0.0003, 0.010)

        toe_time = time - 0.052
        toe = 0.0
        if toe_time >= 0.0:
            toe = 0.22 * math.sin(TAU * 72.0 * toe_time) * envelope(
                toe_time, 0.0007, 0.026)
            toe += 0.16 * body_noise[index] * envelope(toe_time, 0.0003, 0.011)
        samples.append(heel + contact + grit + toe)

    return finish(samples, 0.17)


SOUNDS = (
    ("ShellDrop.wav", make_shell_drop),
    ("ReloadInsert.wav", make_reload_insert),
    ("ReloadCharge.wav", make_reload_charge),
    ("Footstep.wav", make_footstep),
)


def write_text(path, content):
    with path.open("w", encoding="utf-8", newline="\n") as handle:
        handle.write(content)


def write_wav(path, samples):
    frames = bytearray()
    for sample in samples:
        value = int(round(max(-1.0, min(1.0, sample)) * 32767.0))
        frames.extend(struct.pack("<h", value))
    with wave.open(str(path), "wb") as output:
        output.setnchannels(1)
        output.setsampwidth(2)
        output.setframerate(SAMPLE_RATE)
        output.writeframes(bytes(frames))


def main():
    OUTPUT_DIR.mkdir(parents=False, exist_ok=True)
    for filename, synthesizer in SOUNDS:
        samples = synthesizer()
        wav_path = OUTPUT_DIR / filename
        write_wav(wav_path, samples)
        write_text(OUTPUT_DIR / (filename + ".meta"),
                   AUDIO_META.format(guid=GUIDS[filename]))
        peak = max(abs(sample) for sample in samples)
        rms = math.sqrt(sum(sample * sample for sample in samples) / len(samples))
        print("{}: {:.3f} s, peak {:.3f} ({:.1f} dBFS), RMS {:.1f} dBFS, guid {}".format(
            filename,
            len(samples) / SAMPLE_RATE,
            peak,
            20.0 * math.log10(peak),
            20.0 * math.log10(rms),
            GUIDS[filename],
        ))


if __name__ == "__main__":
    main()
