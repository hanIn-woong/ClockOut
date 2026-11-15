"""Clock Out! revisions: life_lost / boss_shout / line_stop — two variants each (A, B)."""
import os
import numpy as np
from synth import SR, OUT, t_, env, bp, lp, hp, partials, noise, place, save
from synth_b import line_stop as _unused  # noqa: F401  (keeps module import check simple)

rng = np.random.default_rng(11)


def piano(f, dur, vel=1.0, B=0.0004):
    t = t_(dur)
    x = np.zeros_like(t)
    for k in range(1, 16):
        fk = k * f * np.sqrt(1 + B * k * k)
        if fk > 9000:
            break
        x += (1 / k ** 1.1) * np.sin(2 * np.pi * fk * t) * np.exp(-t * (0.9 + 0.55 * k) * (1.3 - 0.3 * vel))
    hammer = bp(rng.standard_normal(len(t)), 800, 5000) * env(t, 0.0005, 0.006) * 0.4
    rel = np.clip((dur - t) / (0.35 * dur), 0, 1) ** 1.5      # damper release over the last 35%
    return (x + hammer) * env(t, 0.002, 10.0) * rel * vel


def chord(freqs, dur, vel=1.0, spread=0.008):
    out = np.zeros(int(SR * (dur + spread * len(freqs))))
    for i, f in enumerate(freqs):
        out = place(out, piano(f, dur, vel), i * spread)
    return out


def power_down():
    tp = t_(1.3)
    hz = 30 + 90 * np.exp(-tp / 0.45)
    ph = 2 * np.pi * np.cumsum(hz) / SR
    hum = lp(sum(np.sin(k * ph) / k for k in range(1, 10)), 800) * env(tp, 0.01, 0.6)
    clank = partials(t_(0.4), [380, 910], [1, .5], [.1, .06]) * 0.5
    out = np.zeros(int(SR * 1.5))
    out = place(out, hum * 0.8, 0)
    out = place(out, clank, 1.05)
    return out


# ---- life lost ----
def life_lost_a():
    """factory electric alarm bell, short burst"""
    t = t_(0.75)
    bell = partials(t, [1180, 1180 * 2.71, 1180 * 4.9], [1, .5, .25], [.4, .2, .1])
    strikes = np.zeros_like(t)
    rate = 26
    for i in range(int(0.55 * rate)):
        tk = t_(0.03)
        strikes = place(strikes, bp(rng.standard_normal(len(tk)), 1500, 6000) * env(tk, .0003, .004), i / rate)
    am = 0.55 + 0.45 * (np.sin(2 * np.pi * rate * t) > 0)
    shape = np.clip((0.6 - t) / 0.08, 0, 1)
    return (bell * am * 0.9 + 0.5 * strikes) * shape + bell * 0.25 * (t > 0.6) * np.exp(-(t - 0.6) / 0.08)


def life_lost_b():
    """silent-film pianist 'sting': low dissonant cluster"""
    out = np.zeros(int(SR * 1.3))
    out = place(out, chord([65.4, 69.3, 92.5, 98.0], 1.2, 1.0, 0.004), 0)          # C2 Db2 F#2 G2
    out = place(out, 0.55 * chord([277.2, 293.7, 415.3], 1.2, 0.8, 0.003), 0.0)     # C#4 D4 G#4
    return out


# ---- boss shout ----
def low_brass(t, f0, cutoff, growl=0.0):
    ph = 2 * np.pi * np.cumsum(f0) / SR
    out = np.zeros_like(t)
    for k in range(1, 30):
        out += 1 / (1 + (k * f0 / cutoff) ** 3) / k ** 0.4 * np.sin(k * ph)
    if growl:
        out *= 1 - growl * (0.5 + 0.5 * np.sin(2 * np.pi * 32 * t))
    return np.tanh(1.8 * out / (np.max(np.abs(out)) + 1e-9))


def boss_shout_a():
    """heavy low brass: BA-BA-BAAM (with growl)"""
    out = np.zeros(int(SR * 1.6))
    for at, dur, f, peak in ((0.0, 0.2, 98.0, .8), (0.25, 0.2, 98.0, .85), (0.5, 0.95, 87.3, 1.0)):
        tn = t_(dur)
        f0 = f * (1 - 0.03 * np.exp(-tn / 0.03)) * (1 - 0.02 * tn / dur)
        cut = 900 + 1700 * env(tn, 0.03, 0.25)
        note = low_brass(tn, f0, cut, growl=0.35) * env(tn, 0.015, dur * 0.8) * peak
        out = place(out, note, at)
    return lp(out, 4000)


VOWELS = {"a": (800, 1200), "o": (500, 900), "e": (550, 1800), "u": (350, 800), "ae": (700, 1700)}


def formant_filter(src, f1, f2):
    return bp(src, f1 * 0.8, f1 * 1.25) * 1.0 + bp(src, f2 * 0.85, f2 * 1.18) * 0.6


def boss_shout_b():
    """muffled shouting through a tinny wall speaker: voice-like contour, no words"""
    syll = [("a", .11, 165), ("o", .09, 175), ("ae", .14, 190), ("u", .08, 170),
            ("a", .12, 200), ("e", .1, 185), ("a", .32, 215)]
    out = np.zeros(int(SR * 1.4))
    at = 0.03
    for v, d, f in syll:
        tn = t_(d + 0.03)
        f0 = f * (1 + 0.05 * np.sin(2 * np.pi * 7 * tn)) * (1 + 0.08 * (tn / tn[-1]) * (1 if d > .2 else -0.5))
        ph = 2 * np.pi * np.cumsum(f0) / SR
        src = sum(np.sin(k * ph) / k ** 0.8 for k in range(1, 40))
        src += 0.15 * rng.standard_normal(len(tn))
        f1, f2 = VOWELS[v]
        s = formant_filter(src, f1, f2) * env(tn, 0.01, d * 0.7)
        out = place(out, s, at)
        at += d + 0.015
    speaker = bp(out, 450, 3200, 4)
    speaker = np.tanh(3.0 * speaker / (np.max(np.abs(speaker)) + 1e-9))
    hiss = bp(rng.standard_normal(len(out)), 2000, 6000) * 0.04 * (np.abs(out) > 1e-4)
    return speaker + hiss


# ---- line stop ----
def line_stop_a():
    """power-down + projector film running out (flapping that slows and stops)"""
    out = np.zeros(int(SR * 3.6))
    out = place(out, power_down(), 0)
    t0, T = 1.15, 2.0
    tt = 0.0
    while tt < T:
        rate = 22 * (1 - tt / T) ** 1.4 + 2
        tk = t_(0.025)
        flap = bp(rng.standard_normal(len(tk)), 900, 4500) * env(tk, .0004, .005) * (1 - 0.6 * tt / T)
        flap += partials(tk, [1600], [0.3], [0.004])
        out = place(out, flap, t0 + tt)
        tt += 1 / rate
    tw = t_(T)
    whir = np.sin(2 * np.pi * np.cumsum(180 * np.exp(-tw / 0.9) + 30) / SR) * env(tw, 0.05, 0.8) * 0.18
    out = place(out, whir, t0)
    return out


def line_stop_b():
    """power-down + low piano minor chord sinking to the end"""
    out = np.zeros(int(SR * 4.0))
    out = place(out, power_down(), 0)
    out = place(out, 0.8 * chord([110.0, 130.8, 164.8], 0.8, 0.8), 1.2)        # A2 C3 E3 (Am)
    out = place(out, 0.9 * chord([98.0, 116.5, 146.8], 0.8, 0.8), 1.75)        # G2 Bb2 D3 (Gm)
    out = place(out, 1.0 * chord([55.0, 82.4, 110.0, 130.8], 1.9, 0.9), 2.3)   # A1 E2 A2 C3 (Am low)
    return out


SFX_C = {
    "sfx_life_lost_A_bell.wav": (life_lost_a, .7),
    "sfx_life_lost_B_piano.wav": (life_lost_b, .8),
    "sfx_boss_shout_A_brass.wav": (boss_shout_a, .8),
    "sfx_boss_shout_B_speaker.wav": (boss_shout_b, .7),
    "sfx_line_stop_A_reel.wav": (line_stop_a, .8),
    "sfx_line_stop_B_piano.wav": (line_stop_b, .8),
}

if __name__ == "__main__":
    d = os.path.join(os.path.dirname(os.path.abspath(__file__)), "variants")
    os.makedirs(d, exist_ok=True)
    import synth
    synth.OUT = d
    for name, (fn, peak) in SFX_C.items():
        synth.save(name, fn(), peak)
    print("ok", sorted(os.listdir(d)))


# ---- boss shout, developed from A (low brass) ----
def timpani(f, dur, vel=1.0):
    t = t_(dur)
    body = partials(t, [f, f * 1.5, f * 1.98, f * 2.44], [1, .5, .35, .2], [.5, .3, .2, .12])
    skin = lp(rng.standard_normal(len(t)), 600) * env(t, .001, .03) * .6
    return (body + skin) * vel


def boss_shout_a2():
    """'talking' low trombone with a wah mute: an angry sentence-like rhythm, ending on a long falling note"""
    syl = [(0.10, 110, 'o'), (0.08, 117, 'a'), (0.13, 123, 'a'), (0.09, 110, 'u'),
           (0.11, 131, 'a'), (0.10, 123, 'o'), (0.55, 139, 'a')]
    wahs = {'a': 1900, 'o': 1100, 'u': 700}
    out = np.zeros(int(SR * 1.6))
    at = 0.0
    for i, (d, f, v) in enumerate(syl):
        tn = t_(d + 0.02)
        last = i == len(syl) - 1
        f0 = f * (1 - 0.04 * np.exp(-tn / 0.02)) * ((1 - 0.18 * tn / tn[-1]) if last else 1)
        cut = 450 + (wahs[v] - 450) * np.clip(tn / 0.04, 0, 1) * (np.exp(-tn / 0.35) if last else 1)
        note = low_brass(tn, f0, cut, growl=0.45 if last else 0.25) * env(tn, 0.01, d * (0.9 if last else 0.6))
        out = place(out, note * (1.0 if last else 0.8), at)
        at += d + 0.025
    out = place(out, 0.6 * timpani(65.4, 0.9), at - 0.6)        # thump under the last word
    return lp(out, 3800)


def boss_shout_a3():
    """low brass hits doubled by timpani: BAM! BAM! BAAAM (heavier, more orchestral)"""
    out = np.zeros(int(SR * 1.8))
    for at, dur, f, peak in ((0.0, 0.22, 82.4, .8), (0.28, 0.22, 82.4, .85), (0.56, 1.05, 73.4, 1.0)):
        tn = t_(dur)
        f0 = f * (1 - 0.04 * np.exp(-tn / 0.02)) * (1 - (0.05 * tn / dur if dur > 0.5 else 0))
        cut = 700 + 1500 * env(tn, 0.02, 0.3)
        brassy = low_brass(tn, f0, cut, growl=0.4) + 0.6 * low_brass(tn, f0 * 1.5, cut * 1.2, growl=0.3)
        out = place(out, brassy * env(tn, 0.012, dur * 0.8) * peak, at)
        out = place(out, timpani(f * 0.5 if f > 80 else 41.2, 0.7, 0.9), at)
    roll = np.zeros(int(SR * 1.0))
    for i in range(18):
        roll = place(roll, timpani(36.7, 0.25, 0.25 * (1 - i / 18)), i * 0.05)
    out = place(out, roll, 0.62)
    return lp(out, 4000)


if __name__ == "__main__":
    d = os.path.join(os.path.dirname(os.path.abspath(__file__)), "variants")
    import synth
    synth.OUT = d
    synth.save("sfx_boss_shout_A2_talking.wav", boss_shout_a2(), .8)
    synth.save("sfx_boss_shout_A3_timpani.wav", boss_shout_a3(), .8)
    print("ok2")
