"""Clock Out! B-grade SFX (docs/audio-plan.md #9-17). Uses helpers from synth.py."""
import os
import numpy as np
from synth import SR, OUT, t_, env, bp, lp, hp, partials, noise, place, save, key


def brass(t, f0, cutoff, n=14):
    """additive brass-like tone: harmonics 1..n with a soft low-pass at cutoff(t)"""
    ph = 2 * np.pi * np.cumsum(f0) / SR if np.ndim(f0) else 2 * np.pi * f0 * t
    out = np.zeros_like(t)
    f0v = f0 if np.ndim(f0) else np.full_like(t, f0)
    for k in range(1, n + 1):
        g = 1 / (1 + (k * f0v / cutoff) ** 4)
        out += g / k ** 0.6 * np.sin(k * ph)
    return out


# 9 life lost (3 mistakes): slide whistle going down
def life_lost():
    t = t_(0.75)
    f = 1500 * np.exp(-2.2 * t) + 330
    f = f * (1 + 0.012 * np.sin(2 * np.pi * 7 * t))
    ph = 2 * np.pi * np.cumsum(f) / SR
    tone = np.sin(ph) + 0.08 * np.sin(2 * ph)
    breath = bp(noise(len(t)), 1500, 5000) * 0.06
    return (tone + breath) * env(t, 0.02, 0.45)


# 10 fly buzz (seamless loop, 2 s)
def fly_loop():
    dur, xf = 2.0, 0.3
    t = t_(dur + xf + 0.01)
    f = 190 + 25 * np.sin(2 * np.pi * 1.5 * t) + 12 * np.sin(2 * np.pi * 3.5 * t + 1)
    ph = 2 * np.pi * np.cumsum(f) / SR
    saw = sum(np.sin(k * ph) / k for k in range(1, 18))
    wings = 0.75 + 0.25 * np.sin(2 * np.pi * 2 * f * t)
    amp = 0.7 + 0.3 * np.sin(2 * np.pi * 1.0 * t + 0.5)
    x = bp(saw * wings * amp, 150, 3500)
    n, m = int(dur * SR), int(xf * SR)
    head, tail = x[:m], x[n:n + m]
    fade = np.linspace(0, 1, m)
    loop = x[:n].copy()
    loop[:m] = head * fade + tail * (1 - fade)
    return loop


# 11 fly swat
def swat():
    t = t_(0.3)
    slap = bp(noise(len(t)), 400, 4000) * env(t, 0.0005, 0.018)
    thump = np.sin(2 * np.pi * 95 * t) * env(t, 0.001, 0.05)
    tail = bp(noise(len(t)), 2000, 6000) * env(t, 0.002, 0.06) * 0.15
    return slap + 0.7 * thump + tail


# 12 boss screen on: relay click + static burst + rising hum
def screen_on():
    t = t_(0.7)
    out = np.zeros_like(t)
    tc = t_(0.06)
    out = place(out, partials(tc, [1800, 4200], [1, .5], [.01, .006]) + bp(noise(len(tc)), 2000, 8000) * env(tc, .0003, .004), 0)
    ts = t_(0.5)
    static = bp(noise(len(ts)), 1500, 7000) * env(ts, 0.005, 0.15) * 0.5
    out = place(out, static, 0.04)
    th = t_(0.62)
    hz = 50 + 70 * (1 - np.exp(-th / 0.12))
    ph = 2 * np.pi * np.cumsum(hz) / SR
    hum = (np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.3 * np.sin(3 * ph)) * env(th, 0.05, 0.3) * 0.5
    out = place(out, hum, 0.06)
    return out


# 13 boss shout: muted trumpet "wa-wa-WAAH" (no voice)
def shout():
    t = t_(1.25)
    out = np.zeros_like(t)
    for at, dur, f0, peak in ((0.0, 0.18, 233, .7), (0.22, 0.18, 233, .75), (0.46, 0.7, 207, 1.0)):
        tn = t_(dur)
        wah = 500 + 1600 * (0.5 - 0.5 * np.cos(2 * np.pi * np.clip(tn / dur, 0, 1)))
        if dur > 0.5:
            wah = 500 + 1500 * np.abs(np.sin(2 * np.pi * 2.2 * tn))
        f = f0 * (1 + 0.02 * np.sin(2 * np.pi * 6 * tn)) * (1 - 0.04 * tn / dur)
        note = brass(tn, f, wah) * env(tn, 0.02, dur * 0.9) * peak
        out = place(out, note, at)
    return out


# 14 release tap (each mash input): lower, softer key tick
def release_tap():
    x = key()
    idx = np.arange(0, len(x) - 1, 0.75)
    return np.interp(idx, np.arange(len(x)), x)


# 15/16 factory steam whistle (three detuned pipes + steam)
def whistle(dur, blasts=1):
    t = t_(dur)
    out = np.zeros_like(t)
    seg = (dur - 0.15 * (blasts - 1)) / blasts
    for b in range(blasts):
        tb = t_(seg)
        rise = 1 - 0.06 * np.exp(-tb / 0.08)
        tone = sum(a * np.sin(2 * np.pi * np.cumsum(f * rise * (1 + 0.004 * np.sin(2 * np.pi * 5.3 * tb))) / SR)
                   for f, a in ((440, 1), (554.4, .8), (659.3, .7), (880, .25)))
        steam = hp(noise(len(tb)), 3000) * 0.1
        shape = np.clip(tb / 0.06, 0, 1) * np.clip((seg - tb) / 0.25, 0, 1)
        out = place(out, (tone + steam) * shape, b * (seg + 0.15))
    return out


def clock_in():
    return whistle(1.3)


def clock_out():
    out = np.zeros(int(SR * 2.9))
    out = place(out, whistle(2.2, blasts=2), 0)
    tb = t_(0.7)
    chime = partials(tb, [1046.5, 1318.5, 1568], [1, .8, .7], [.3, .3, .3]) * 0.35
    out = place(out, chime, 2.15)
    return out


# 17 line stop: machine power-down + sad trombone
def line_stop():
    out = np.zeros(int(SR * 3.4))
    tp = t_(1.3)
    hz = 30 + 90 * np.exp(-tp / 0.45)
    ph = 2 * np.pi * np.cumsum(hz) / SR
    hum = lp(sum(np.sin(k * ph) / k for k in range(1, 10)), 800) * env(tp, 0.01, 0.6)
    clank = partials(t_(0.4), [380, 910], [1, .5], [.1, .06]) * 0.5
    out = place(out, hum * 0.8, 0)
    out = place(out, clank, 1.05)
    notes = ((233.1, 0.32), (220.0, 0.32), (207.7, 0.32), (196.0, 1.1))
    at = 1.25
    for i, (f0, d) in enumerate(notes):
        tn = t_(d)
        vib = 0.03 * np.sin(2 * np.pi * 5.5 * tn) * np.clip((tn - 0.25) / 0.2, 0, 1) if i == 3 else 0
        f = f0 * (1 + vib) * (1 - (0.06 * tn / d if i == 3 else 0))
        note = brass(tn, f, 900) * env(tn, 0.02, d * 0.7) * (1.0 if i == 3 else 0.8)
        out = place(out, note, at)
        at += d + 0.04
    return out


SFX_B = {
    "sfx_life_lost.wav": (life_lost, .7),
    "sfx_fly_buzz_loop.wav": (fly_loop, .45),
    "sfx_fly_swat.wav": (swat, .8),
    "sfx_boss_screen_on.wav": (screen_on, .6),
    "sfx_boss_shout.wav": (shout, .75),
    "sfx_release_tap.wav": (release_tap, .45),
    "sfx_clock_in.wav": (clock_in, .7),
    "sfx_clock_out.wav": (clock_out, .75),
    "sfx_line_stop.wav": (line_stop, .8),
}

if __name__ == "__main__":
    from scipy.io import wavfile
    for name, (fn, peak) in SFX_B.items():
        x = fn()
        if name == "sfx_fly_buzz_loop.wav":   # loop: no fade-out, keep seam clean
            x = x / np.max(np.abs(x)) * peak
            wavfile.write(os.path.join(OUT, name), SR, (x * 32767).astype(np.int16))
        else:
            save(name, x, peak)
    print("ok")
