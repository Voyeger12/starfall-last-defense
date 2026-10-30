"""
STARFALL – score for the campaign ending (end cinematic + credits), built from the story score's instruments.

  0 – 9 s    the fall: riser, the mothership breaks apart (impacts, braams), rumble
  9 – 27 s   aftermath: a soft D major pad, the HAVEN bells from the intro, now without fear
  27 – 96 s  credits: a slow hopeful progression (D – Bm – G – A) with the squadron motif from the intro

Usage:  python Tools/generate_ending_audio.py
Output: Assets/_Starfall/Audio/Music/music_ending.wav
"""
import numpy as np

import generate_cinematic_audio as gca
from generate_cinematic_audio import synth_note, drone, shimmer, braam, riser, impact, write
from generate_audio import SR, midi, noise, lp, adsr

DUR = 96.0


def ending():
    gca.DUR = DUR
    gca.N = int(DUR * SR)
    s = gca.Score()

    # ---- the fall
    s.put("fx", 0.0, riser(2.2), gain=0.45)
    s.put("hits", 2.2, impact(4.5, 34), gain=1.0)
    s.put("hits", 3.4, braam(26, 4.0), gain=0.7)
    s.put("hits", 5.0, impact(4.0, 30), gain=0.8)
    s.put("rumble", 2.2, lp(noise(7.0), 110) * adsr(int(7 * SR), 0.2, 0.5, 0.8, 4.0), gain=0.5)

    # ---- aftermath: hope
    s.put("drone", 8.0, drone([midi(38), midi(45), midi(50)], 20.0, 300, 1200), gain=0.35)
    s.put("shimmer", 9.0, shimmer([74, 78, 81, 86], 18.0), gain=0.15)
    prog = [(9.5, [50, 54, 57, 62]), (13.0, [47, 50, 54, 59]), (16.5, [43, 47, 50, 55]), (20.0, [45, 49, 52, 57]), (23.5, [50, 54, 57, 62])]
    for t, ch in prog:
        for n_ in ch:
            s.put("pad", t, synth_note(midi(n_), 3.4, "saw", cutoff=1300, a=0.9, d=0.6, s=0.85, r=1.8, voices=5, detune=0.012), pan=(n_ % 5 - 2) * 0.25, gain=0.11)
        arp = sorted(ch)
        for k in range(12):
            s.put("bells", t + k * 0.28, synth_note(midi(arp[k % len(arp)] + 24), 0.3, "tri", cutoff=5000, a=0.002, d=0.25, s=0.1, r=0.6), pan=0.6 * np.sin(k * 1.7), gain=0.06)
    s.put("bells", 16.5, synth_note(midi(86), 3.0, "sine", cutoff=8000, a=0.002, d=1.4, s=0.2, r=2.4), gain=0.22)

    # ---- credits: D – Bm – G – A, the squadron motif in major
    bar = 2.4
    chords = [[50, 54, 57], [47, 50, 54], [43, 47, 50], [45, 49, 52]]
    t0 = 27.0
    for i in range(int((DUR - 6 - t0) / bar)):
        t = t0 + i * bar
        ch = chords[i % 4]
        for n_ in ch:
            s.put("pad", t, synth_note(midi(n_), bar, "saw", cutoff=1500, a=0.5, d=0.5, s=0.85, r=1.2, voices=5, detune=0.012), pan=(n_ % 5 - 2) * 0.25, gain=0.1)
        s.put("sub", t, synth_note(midi(ch[0] - 12), bar - 0.1, "sine", cutoff=300, a=0.2, d=0.3, s=0.9, r=0.6), gain=0.3)
        for k in range(8):
            s.put("bells", t + k * bar / 8, synth_note(midi(sorted(ch)[k % 3] + 24), 0.25, "tri", cutoff=5000, a=0.002, d=0.2, s=0.1, r=0.5), pan=0.5 * np.sin(k + i), gain=0.045)
    motif = [(0.0, 74, 0.9), (0.9, 78, 0.45), (1.35, 76, 0.45), (1.8, 74, 1.2), (3.2, 71, 0.6), (3.8, 74, 1.2), (5.2, 81, 1.6), (7.0, 78, 1.8)]
    for rep in range(int((DUR - 8 - 32.0) / 9.6)):
        base = 32.0 + rep * 9.6
        for t, m, d in motif:
            s.put("lead", base + t, synth_note(midi(m), d, "tri", cutoff=2800, a=0.06, d=0.3, s=0.8, r=0.8), pan=0.1, gain=0.2)

    out = s.mixdown({"shimmer": 0.5, "pad": 0.45, "lead": 0.4, "bells": 0.5, "hits": 0.2, "rumble": 0.1})
    n = gca.N
    fade = np.ones(n)
    fade[int((DUR - 7) * SR):] = np.linspace(1, 0, n - int((DUR - 7) * SR)) ** 2
    write("Music", "music_ending", out * fade[:, None], 0.9)


if __name__ == "__main__":
    np.random.seed(4417)
    ending()
