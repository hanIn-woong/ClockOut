"""Clock Out! A-grade SFX synthesizer (PRD 44, docs/audio-plan.md #1-8). 44.1 kHz, 16-bit mono WAV."""
import os
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")
rng = np.random.default_rng(7)


def t_(dur):
    return np.arange(int(SR * dur)) / SR


def env(t, attack, decay):
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    return a * np.exp(-np.maximum(t - attack, 0) / decay)


def bp(x, lo, hi, order=2):
    return sosfilt(butter(order, [lo, hi], btype="band", fs=SR, output="sos"), x)


def lp(x, f, order=2):
    return sosfilt(butter(order, f, btype="low", fs=SR, output="sos"), x)


def hp(x, f, order=2):
    return sosfilt(butter(order, f, btype="high", fs=SR, output="sos"), x)


def partials(t, freqs, amps, decays):
    return sum(a * np.sin(2 * np.pi * f * t) * np.exp(-t / d) for f, a, d in zip(freqs, amps, decays))


def noise(n):
    return rng.standard_normal(n)


def place(total, clip, at):
    clip = clip.copy()
    f = min(int(0.012 * SR), len(clip) // 3)
    clip[-f:] *= np.linspace(1, 0, f) ** 2
    i = int(at * SR)
    total[i:i + len(clip)] += clip[:len(total) - i]
    return total


def save(name, x, peak=0.85):
    x = x - np.mean(x)
    fade = int(0.004 * SR)
    x[-fade:] *= np.linspace(1, 0, fade)
    f2 = int(0.02 * SR)
    x[-f2:] *= np.linspace(1, 0, f2) ** 2
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    os.makedirs(OUT, exist_ok=True)
    wavfile.write(os.path.join(OUT, name), SR, (x * 32767).astype(np.int16))


# 1 key: light metal tick (very short)
def key():
    t = t_(0.09)
    tone = partials(t, [1850, 3720, 5600], [1, .5, .25], [.018, .010, .006])
    click = bp(noise(len(t)), 2500, 7000) * env(t, .0005, .004)
    return tone + .6 * click


# 2 complete: wrench "clang" + a tiny upward chime
def complete():
    t = t_(0.5)
    clang = partials(t, [820, 1910, 2980, 4230], [1, .7, .45, .3], [.16, .09, .06, .04])
    click = bp(noise(len(t)), 1500, 6000) * env(t, .0005, .006)
    chime = np.zeros_like(t)
    t2 = t_(0.38)
    chime = place(chime, .35 * partials(t2, [1568, 3136], [1, .3], [.12, .06]), .06)
    return clang + .5 * click + chime


# 3 mistake: cartoon "boing" (wobbling, falling spring)
def mistake():
    t = t_(0.42)
    f = 210 * np.exp(-1.6 * t) + 70 * np.sin(2 * np.pi * 13 * t) * np.exp(-5 * t)
    ph = 2 * np.pi * np.cumsum(f) / SR
    tone = (np.sin(ph) + .35 * np.sin(2 * ph) + .15 * np.sin(3 * ph)) * env(t, .004, .16)
    return tone


# 4 move: short whoosh (swept band noise, 0.12 s)
def move():
    t = t_(0.16)
    n = noise(len(t))
    lo = bp(n, 500, 1800)
    hi = bp(n, 1800, 5000)
    mix = t / t[-1]
    x = (1 - mix) * lo + mix * hi
    shape = np.sin(np.pi * np.clip(t / 0.14, 0, 1)) ** 1.5
    return x * shape


# 5 gate lift: pneumatic "pssht" + mechanical clunk
def gate_lift():
    t = t_(0.5)
    out = np.zeros_like(t)
    tc = t_(0.12)
    clunk = (np.sin(2 * np.pi * 110 * tc) + .5 * np.sin(2 * np.pi * 240 * tc)) * env(tc, .001, .035)
    clunk += .4 * bp(noise(len(tc)), 300, 1500) * env(tc, .0005, .01)
    out = place(out, clunk, 0.0)
    tp = t_(0.36)
    hiss = hp(noise(len(tp)), 3000) * env(tp, .01, .11)
    out = place(out, .55 * hiss, 0.05)
    tk = t_(0.08)
    tick = partials(tk, [1400, 2900], [1, .4], [.02, .01])
    out = place(out, .5 * tick, 0.36)
    return out


# 6 alert: desk bell "ding-ding"
def alert():
    t = t_(0.85)
    out = np.zeros_like(t)
    tb = t_(0.65)
    bell = partials(tb, [2350, 2350 * 2.76, 2350 * 5.4], [1, .45, .2], [.25, .12, .06])
    strike = bp(noise(len(tb)), 3000, 8000) * env(tb, .0003, .003)
    one = bell + .4 * strike
    out = place(out, one, 0.0)
    out = place(out, .85 * one, 0.13)
    return out


# 7 trapdoor drop: latch "clack" -> fall -> heavy metal "thud" + rattle
def trapdoor():
    t = t_(0.85)
    out = np.zeros_like(t)
    tl = t_(0.1)
    latch = partials(tl, [1250, 2600, 4100], [1, .6, .3], [.03, .02, .012]) + .7 * bp(noise(len(tl)), 2000, 7000) * env(tl, .0003, .004)
    out = place(out, .7 * latch, 0.0)
    ts = t_(0.18)
    squeak = np.sin(2 * np.pi * np.cumsum(900 - 500 * ts / ts[-1]) / SR) * env(ts, .01, .06) * .15
    out = place(out, squeak, 0.03)
    tt = t_(0.6)
    thud = (np.sin(2 * np.pi * 62 * tt) + .6 * np.sin(2 * np.pi * 131 * tt)) * env(tt, .002, .09)
    thud += .5 * lp(noise(len(tt)), 900) * env(tt, .001, .04)
    thud += .35 * partials(tt, [540, 1270, 1980], [1, .6, .4], [.12, .07, .05])   # metal bin ring
    out = place(out, thud, 0.2)
    tr = t_(0.12)
    for k, at in enumerate((0.33, 0.41, 0.47)):
        r = partials(tr, [1700 + 300 * k, 3500], [1, .4], [.02, .012]) * (.35 - .08 * k)
        out = place(out, r, at)
    return out


# 8 timer tick: dry clock tick (played on each warning blink)
def tick():
    t = t_(0.05)
    body = bp(noise(len(t)), 1800, 4500, 3) * env(t, .0003, .005)
    res = partials(t, [2200, 3300], [1, .5], [.008, .005])
    return body + .6 * res


SFX = {
    "sfx_key.wav": (key, .55),
    "sfx_complete.wav": (complete, .8),
    "sfx_mistake.wav": (mistake, .8),
    "sfx_move.wav": (move, .5),
    "sfx_gate_lift.wav": (gate_lift, .7),
    "sfx_alert.wav": (alert, .75),
    "sfx_trapdoor_drop.wav": (trapdoor, .9),
    "sfx_timer_tick.wav": (tick, .55),
}

if __name__ == "__main__":
    for name, (fn, peak) in SFX.items():
        save(name, fn(), peak)
    print("ok", sorted(os.listdir(OUT)))
