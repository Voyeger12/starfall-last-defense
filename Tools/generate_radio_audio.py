"""
STARFALL – sound for the in-mission radio: the comm channel opening (two short chirps over band-passed static).

Kept apart from generate_audio.py so the existing effects are not re-rendered.

Usage:  python Tools/generate_radio_audio.py
Output: Assets/_Starfall/Audio/SFX/radio_in.wav
"""
import os
import wave

import numpy as np
from scipy import signal

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Starfall", "Audio", "SFX", "radio_in.wav")
RNG = np.random.default_rng(77)


def env(n, a, r):
    e = np.ones(n)
    na, nr = int(a * SR), int(r * SR)
    e[:na] = np.linspace(0, 1, na)
    e[-nr:] *= np.linspace(1, 0, nr)
    return e


def chirp(f0, f1, dur):
    t = np.arange(int(dur * SR)) / SR
    f = np.linspace(f0, f1, len(t))
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sign(np.sin(ph)) * 0.35 + np.sin(ph) * 0.65
    return x * env(len(t), 0.003, dur * 0.4)


def main():
    total = int(0.42 * SR)
    out = np.zeros(total)
    # static burst, band-passed like a radio channel
    noise = RNG.normal(0, 1, total)
    b, a = signal.butter(2, [900 / (SR / 2), 3400 / (SR / 2)], btype="band")
    static = signal.lfilter(b, a, noise)
    static *= np.exp(-np.arange(total) / (0.09 * SR)) * 0.55
    out += static
    # two chirps: the channel opens
    for start, (f0, f1) in [(0.02, (1500, 2100)), (0.10, (2100, 2600))]:
        c = chirp(f0, f1, 0.055)
        i = int(start * SR)
        out[i:i + len(c)] += c * 0.7
    # band-limit everything like a small speaker
    b, a = signal.butter(2, [400 / (SR / 2), 5200 / (SR / 2)], btype="band")
    out = signal.lfilter(b, a, out)
    out = out / (np.max(np.abs(out)) + 1e-9) * 0.8
    fl = int(0.03 * SR)
    out[-fl:] *= np.linspace(1, 0, fl)
    pcm = (np.clip(out, -1, 1) * 32767).astype("<i2")
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with wave.open(OUT, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    print("wrote", OUT)


if __name__ == "__main__":
    main()
