"""Boss shout: low-register, non-brass candidates (organ / piano / factory horn)."""
import os
import numpy as np
import synth
from synth import SR, t_, env, bp, lp, partials, place
from synth_c import piano, chord, timpani

rng = np.random.default_rng(23)


# C1: theater organ (silent-film cinemas used them): low diminished stab x2, then held with tremulant
def organ_note(f, dur, trem=0.0):
    t = t_(dur)
    x = np.zeros_like(t)
    for ratio, a in ((0.5, .9), (1, 1), (2, .55), (3, .25), (4, .3), (6, .12), (8, .15)):   # 16', 8', 4', 2 2/3', 2'...
        x += a * np.sin(2 * np.pi * f * ratio * t * (1 + 0.0015 * ratio))
    if trem:
        x *= 1 - trem * (0.5 + 0.5 * np.sin(2 * np.pi * 6.5 * t))
    chiff = bp(rng.standard_normal(len(t)), 1000, 4000) * env(t, .002, .03) * .15
    shape = np.clip(t / 0.03, 0, 1) * np.clip((dur - t) / 0.06, 0, 1)
    return (x + chiff) * shape


def organ_chord(fs, dur, trem=0.0):
    return sum(organ_note(f, dur, trem) for f in fs)


def shout_organ():
    dim = [65.4, 77.8, 92.5, 110.0]                 # C2 Eb2 F#2 A2 (diminished 7th: classic villain chord)
    out = np.zeros(int(SR * 1.7))
    out = place(out, organ_chord(dim, 0.2), 0.0)
    out = place(out, organ_chord(dim, 0.2), 0.28)
    low = [61.7, 73.4, 87.3, 103.8]                 # B1 D2 F2 Ab2 (half-step down, held)
    out = place(out, organ_chord(low, 1.1, trem=0.25), 0.56)
    return lp(out, 3500)


# C2: low piano — rumbling bass tremolo with accented octaves (silent-film villain accompaniment)
def shout_piano():
    out = np.zeros(int(SR * 1.8))
    # tremolo between C1/C2 and Gb1/Gb2
    i, tt = 0, 0.0
    while tt < 1.35:
        f = (32.7, 46.2)[i % 2]
        out = place(out, 0.45 * chord([f, f * 2], 0.25, 0.7, 0.0), tt)
        tt += 0.055; i += 1
    for at, fs in ((0.0, [32.7, 65.4, 77.8]), (0.3, [32.7, 65.4, 77.8]), (0.62, [30.9, 61.7, 73.4, 92.5])):
        out = place(out, 1.1 * chord(fs, 1.1 if at > 0.5 else 0.3, 1.0, 0.003), at)
    return out


# C3: factory diaphone horn — huge low "BWAAAH" bursts (the factory itself yells)
def diaphone(f, dur):
    t = t_(dur)
    f0 = f * (1 - 0.12 * np.exp(-t / 0.06))                       # pitch scoops up at the start
    ph = 2 * np.pi * np.cumsum(f0) / SR
    x = sum((1 / k ** 0.7) * np.sin(k * ph) for k in range(1, 25))
    x = np.tanh(2.2 * x / np.max(np.abs(x)))
    grunt = lp(rng.standard_normal(len(t)), 400) * 0.15
    shape = np.clip(t / 0.05, 0, 1) * np.clip((dur - t) / 0.12, 0, 1)
    return lp(x + grunt, 2200) * shape


def shout_horn():
    out = np.zeros(int(SR * 1.7))
    out = place(out, 0.8 * diaphone(73.4, 0.22), 0.0)
    out = place(out, 0.85 * diaphone(73.4, 0.22), 0.3)
    big = diaphone(69.3, 1.0) * (1 - 0.15 * np.sin(2 * np.pi * 4 * t_(1.0)))
    out = place(out, big, 0.6)
    return out


if __name__ == "__main__":
    d = os.path.join(os.path.dirname(os.path.abspath(__file__)), "variants")
    synth.OUT = d
    synth.save("sfx_boss_shout_C1_organ.wav", shout_organ(), .8)
    synth.save("sfx_boss_shout_C2_piano.wav", shout_piano(), .85)
    synth.save("sfx_boss_shout_C3_horn.wav", shout_horn(), .8)
    print("ok")
