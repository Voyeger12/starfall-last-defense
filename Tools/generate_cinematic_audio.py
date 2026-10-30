"""
STARFALL – score and sound design of the story cinematic (original, procedural, no samples).

The score is written against the shot timeline of Assets/_Starfall/Cinematics (seconds):
   0.0  S1 establishing  – Earth at peace: low drone, high shimmer, space wind
   7.0  S2 reveal        – the carrier emerges: two low "brass" hits, a pulse wakes up
  15.0  S3 impact        – riser, the first strike (18.0), percussion and a minor progression
  24.0  S4 exodus        – percussion drops away, a lonely lead over Dm–Bb–F–C
  33.0  S5 haven         – the music opens to major, bell arpeggios, a chime on the title
  42.0  S6 threat        – a cut to silence, heartbeat sub, dissonant swell, hits on the dome impacts
  50.0  S7 squadron      – riser, full hit on the title (52.0), driving rhythm, final chord rings out
Music/music_story.wav  and  SFX/story_*.wav  (placed on the timeline's SFX track)

Run:  python Tools/generate_cinematic_audio.py
"""
import numpy as np

from generate_audio import (SR, adsr, bp, dist, env_exp, hp, kick, lp, midi, noise, osc, reverb_ir, snare, sweep_lp,
                            tom, write)
from scipy import signal

DUR = 63.0


def synth_note(freq, dur, kind="saw", detune=0.0, cutoff=3000, a=0.005, d=0.1, s=0.7, r=0.08, voices=1):
    """Like generate_audio.synth_note, with sample-exact lengths for any duration."""
    n = int(round((dur + r) * SR))
    t = np.arange(n) / SR
    x = np.zeros(n)
    for v in range(voices):
        det = 1 + detune * (v - (voices - 1) / 2) / max(1, voices - 1) * 2 if voices > 1 else 1
        ph = 2 * np.pi * freq * det * t + np.random.uniform(0, 6.28)
        if kind == "sine":
            x += np.sin(ph)
        elif kind == "tri":
            x += 2 * np.abs(2 * ((ph / (2 * np.pi)) % 1.0) - 1) - 1
        else:
            x += 2 * ((ph / (2 * np.pi)) % 1.0) - 1
    return lp(x / voices, cutoff) * adsr(n, a, d, s, r)
N = int(DUR * SR)


class Score:
    def __init__(self):
        self.buses = {}

    def bus(self, name):
        if name not in self.buses:
            self.buses[name] = np.zeros((N, 2))
        return self.buses[name]

    def put(self, name, t, mono, pan=0.0, gain=1.0):
        b = self.bus(name)
        st = int(t * SR)
        if st >= N:
            return
        seg = mono[: N - st] * gain
        l, r = np.cos((pan + 1) * np.pi / 4) * 1.414, np.sin((pan + 1) * np.pi / 4) * 1.414
        b[st:st + len(seg), 0] += seg * l
        b[st:st + len(seg), 1] += seg * r

    def automate(self, name, points):
        """Volume automation: list of (time, gain), linear in between."""
        ts = np.array([p[0] for p in points]) * SR
        gs = np.array([p[1] for p in points])
        env = np.interp(np.arange(N), ts, gs)
        self.bus(name)[:] *= env[:, None]

    def mixdown(self, reverb_send):
        out = np.zeros((N, 2))
        for k, b in self.buses.items():
            out += b
            if k in reverb_send:
                ir = reverb_ir(4.5, 1.8, seed=len(k), stereo=True)
                out += np.stack([signal.fftconvolve(b[:, c], ir[:, c])[:N] for c in range(2)], axis=1) * reverb_send[k]
        return np.tanh(out * 0.9)


def drone(freqs, dur, cutoff0, cutoff1, voices=5, detune=0.008):
    x = np.zeros(int(dur * SR))
    for f in freqs:
        for v in range(voices):
            det = 1 + detune * (v - (voices - 1) / 2)
            x += osc("saw", f * det, dur, phase0=np.random.uniform(0, 6.28))
    x /= len(freqs) * voices
    return sweep_lp(x, cutoff0, cutoff1, curve=1.2, bands=12) * adsr(len(x), 3.0, 0.5, 1.0, 3.0)


def shimmer(notes, dur):
    t = np.arange(int(dur * SR)) / SR
    x = sum(np.sin(2 * np.pi * midi(n) * t + i) * (0.6 + 0.4 * np.sin(2 * np.pi * (0.13 + 0.05 * i) * t)) for i, n in enumerate(notes))
    return x / len(notes) * adsr(len(t), 2.5, 0.5, 1.0, 3.0)


def braam(root_midi, dur=4.0):
    n = int(dur * SR)
    x = np.zeros(n)
    for m, g in ((root_midi, 1.0), (root_midi + 12, 0.6), (root_midi + 7, 0.5), (root_midi - 12, 0.7)):
        for v in range(4):
            x += osc("saw", midi(m) * (1 + 0.006 * (v - 1.5)), dur, phase0=v) * g
    x = sweep_lp(x / 12, 180, 1400, curve=0.4, bands=10)
    x = dist(x * 2.2, 1.8) * adsr(n, 0.08, 0.6, 0.55, 2.2)
    return x + lp(noise(dur), 200) * env_exp(n, 0.4) * 0.3


def riser(dur):
    n = int(dur * SR)
    x = sweep_lp(noise(dur), 300, 9000, curve=2.2, bands=12) * np.linspace(0, 1, n) ** 2.2
    tone = osc("saw", np.geomspace(110, 880, n)) * np.linspace(0, 1, n) ** 3 * 0.3
    return x + lp(tone, 3000)


def impact(dur=3.5, sub=46):
    n = int(dur * SR)
    body = osc("sine", np.geomspace(sub * 2.2, sub, n)) * env_exp(n, 0.55)
    crack = bp(noise(dur), 300, 6000) * env_exp(n, 0.12)
    tail = lp(noise(dur), 700) * env_exp(n, 1.0) * 0.5
    return dist(body * 1.4 + crack * 0.7 + tail, 1.6)


def heartbeat():
    a = osc("sine", np.geomspace(70, 40, int(0.35 * SR))) * env_exp(int(0.35 * SR), 0.09)
    b = np.pad(a * 0.6, (int(0.22 * SR), 0))
    a = np.pad(a, (0, len(b) - len(a)))
    return a + b


def score():
    s = Score()
    D1, A1, D2, F2, A2 = midi(26), midi(33), midi(38), midi(41), midi(45)

    # ---- S1/S2: the void, then the reveal
    s.put("drone", 0.0, drone([D1, A1, D2], 26.0, 120, 900), gain=0.55)
    s.put("shimmer", 1.5, shimmer([74, 81, 86, 93], 21.0), pan=0.0, gain=0.16)
    s.put("wind", 0.0, bp(noise(24.0), 200, 1800) * adsr(int(24 * SR), 4, 1, 0.8, 4) * (0.6 + 0.4 * np.sin(np.arange(int(24 * SR)) / SR * 0.4))[:], gain=0.07)
    s.put("hits", 8.6, braam(26, 4.5), gain=0.65)
    s.put("hits", 12.4, braam(27, 3.8), gain=0.5)          # a semitone up: wrongness
    for k in range(int((24 - 11) * 100 / 60 * 4)):         # 16th pulse, 100 bpm, swelling
        t = 11.0 + k * 0.15
        g = 0.05 + 0.18 * min(1.0, (t - 11.0) / 7.0)
        s.put("pulse", t, synth_note(D2 * (2 if k % 4 == 3 else 1), 0.12, "saw", cutoff=600 + 1800 * min(1, (t - 11) / 10), a=0.003, d=0.08, s=0.3, r=0.05), pan=0.3 * np.sin(k), gain=g)

    # ---- S3: the strike
    s.put("fx", 16.4, riser(1.6), gain=0.35)
    s.put("hits", 18.0, impact(4.0, 40), gain=0.9)
    for i, (t, f) in enumerate(((19.5, 98), (20.25, 98), (21.0, 82), (21.75, 98), (22.5, 110), (23.25, 73))):
        s.put("perc", t, tom(f, 0.6), pan=(-0.3 if i % 2 else 0.3), gain=0.55)
    prog = [(18.0, [50, 53, 57]), (20.0, [46, 50, 53]), (22.0, [43, 46, 50]), (23.0, [45, 49, 52])]
    for t, ch in prog:
        for n_ in ch:
            s.put("strings", t, synth_note(midi(n_), 2.2, "saw", cutoff=1600, a=0.4, d=0.5, s=0.8, r=1.2, voices=4, detune=0.01), pan=(n_ % 3 - 1) * 0.4, gain=0.12)

    # ---- S4: exodus – loneliness
    s.put("drone", 24.0, drone([D1, A1], 10.0, 500, 260), gain=0.35)
    prog = [(24.0, [50, 53, 57]), (26.25, [46, 50, 53]), (28.5, [41, 45, 48]), (30.75, [48, 52, 55])]
    for t, ch in prog:
        for n_ in ch:
            s.put("pad", t, synth_note(midi(n_), 2.4, "saw", cutoff=900, a=0.9, d=0.6, s=0.8, r=1.6, voices=5, detune=0.012), pan=(n_ % 5 - 2) * 0.25, gain=0.12)
    melody = [(24.6, 74, 1.4), (26.0, 72, 0.6), (26.6, 69, 1.6), (28.6, 65, 1.0), (29.6, 67, 0.8), (30.6, 69, 1.2), (31.8, 67, 1.6)]
    for t, m, d in melody:
        s.put("lead", t, synth_note(midi(m), d, "tri", cutoff=2600, a=0.12, d=0.3, s=0.75, r=0.9), pan=0.1, gain=0.22)

    # ---- S5: HAVEN – hope
    prog = [(33.0, [46, 50, 53, 57]), (35.25, [41, 45, 48, 52]), (37.5, [48, 52, 55, 59]), (39.75, [41, 45, 48, 53])]
    for t, ch in prog:
        for n_ in ch:
            s.put("pad", t, synth_note(midi(n_), 2.4, "saw", cutoff=1500, a=0.7, d=0.6, s=0.85, r=1.6, voices=5, detune=0.012), pan=(n_ % 5 - 2) * 0.25, gain=0.12)
        s.put("sub", t, synth_note(midi(ch[0] - 12), 2.3, "sine", cutoff=300, a=0.3, d=0.3, s=0.9, r=0.8), gain=0.35)
        arp = sorted(ch)
        for k in range(9):
            s.put("bells", t + k * 0.25, synth_note(midi(arp[k % len(arp)] + 24), 0.3, "tri", cutoff=5000, a=0.002, d=0.25, s=0.1, r=0.6), pan=0.6 * np.sin(k * 1.7), gain=0.07)
    s.put("bells", 36.9, synth_note(midi(81), 2.5, "sine", cutoff=8000, a=0.002, d=1.2, s=0.2, r=2.0), gain=0.25)   # title chime
    s.put("bells", 36.9, synth_note(midi(88), 2.5, "sine", cutoff=8000, a=0.002, d=1.0, s=0.1, r=2.0), gain=0.12)

    # ---- S6: threat – silence, heartbeat, swell
    for k in range(8):
        s.put("heart", 42.9 + k * 0.85, heartbeat(), gain=0.5 + 0.05 * k)
    cluster = drone([midi(38), midi(39), midi(45), midi(46)], 8.5, 150, 1500)
    s.put("drone", 42.8, cluster, gain=0.4)
    s.put("hits", 44.2, braam(26, 4.0), gain=0.75)
    for t in (46.0, 47.5, 49.0):
        s.put("hits", t, impact(2.5, 50), gain=0.5)

    # ---- S7: squadron – the stand
    s.put("fx", 50.2, riser(1.8), gain=0.4)
    s.put("hits", 52.0, impact(4.0, 38), gain=0.8)
    beat = 60 / 120
    for k in range(int((57.0 - 52.0) / beat)):
        t = 52.0 + k * beat
        s.put("perc", t, kick(0.5, 130, 40), gain=0.6)
        if k % 2 == 1:
            s.put("perc", t, snare(0.3), gain=0.35)
        s.put("perc", t + beat / 2, tom(140 if k % 4 < 2 else 120, 0.25), pan=0.3, gain=0.18)
    prog = [(52.0, [50, 53, 57, 62]), (53.5, [46, 50, 53, 58]), (55.0, [48, 52, 55, 60]), (56.0, [45, 49, 52, 57])]
    for t, ch in prog:
        for n_ in ch:
            s.put("strings", t, synth_note(midi(n_), 1.5, "saw", cutoff=2600, a=0.05, d=0.4, s=0.85, r=0.6, voices=5, detune=0.012), pan=(n_ % 3 - 1) * 0.4, gain=0.12)
    motif = [(52.0, 74, 0.7), (52.75, 77, 0.35), (53.1, 76, 0.35), (53.5, 74, 0.9), (54.5, 72, 0.4), (55.0, 76, 0.9), (56.0, 81, 0.9)]
    for t, m, d in motif:
        s.put("lead", t, synth_note(midi(m), d, "saw", cutoff=3200, a=0.02, d=0.2, s=0.8, r=0.4, voices=3, detune=0.008), gain=0.2)
    # final chord: D major (the picardy third – hope), ringing out
    for n_ in (38, 50, 54, 57, 62, 66):
        s.put("final", 57.0, synth_note(midi(n_), 3.0, "saw", cutoff=2200, a=0.06, d=1.0, s=0.75, r=2.8, voices=5, detune=0.01), pan=(n_ % 5 - 2) * 0.25, gain=0.13)
    s.put("hits", 57.0, impact(3.5, 36), gain=0.55)

    # the cut to silence at 42.0 and a gentle ending
    for name in list(s.buses):
        if name not in ("heart", "drone", "hits", "final"):
            s.automate(name, [(0, 1), (41.6, 1), (42.0, 0), (49.8, 0), (50.0, 1), (DUR, 1)])
    s.automate("drone", [(0, 1), (41.6, 1), (42.0, 0), (42.8, 1), (50.5, 1), (51.5, 0.3), (DUR, 0.3)])
    out = s.mixdown({"shimmer": 0.5, "pad": 0.45, "strings": 0.3, "lead": 0.4, "bells": 0.5, "hits": 0.2, "perc": 0.1, "final": 0.5, "heart": 0.15})
    fade = np.ones(N)
    fade[int(60.0 * SR):] = np.linspace(1, 0, N - int(60.0 * SR)) ** 2
    write("Music", "music_story", out * fade[:, None], 0.9)


def sfx():
    write("SFX", "story_whoosh", hp(sweep_lp(noise(1.4), 400, 5000, curve=0.8), 150) * adsr(int(1.4 * SR), 0.6, 0.2, 0.5, 0.6))
    write("SFX", "story_beam", (osc("saw", np.geomspace(1400, 300, int(0.5 * SR))) * 0.5 + bp(noise(0.5), 800, 5000)) * env_exp(int(0.5 * SR), 0.12))
    write("SFX", "story_boom", impact(3.0, 44))
    write("SFX", "story_engine", lp(osc("saw", np.geomspace(55, 110, int(3.0 * SR))) * 0.5 + noise(3.0) * 0.6, 900) * adsr(int(3 * SR), 0.6, 0.5, 0.8, 1.4))
    write("SFX", "story_rumble", lp(noise(5.0), 120) * adsr(int(5 * SR), 1.5, 0.5, 0.9, 2.0))


if __name__ == "__main__":
    np.random.seed(2291)
    score()
    sfx()
