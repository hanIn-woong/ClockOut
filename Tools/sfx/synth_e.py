"""Clock Out! C-grade SFX (docs/audio-plan.md #18-21): UI click, typewriter, factory ambience loop, projector loop."""
import os
import numpy as np
from scipy.io import wavfile
import synth
from synth import SR, t_, env, bp, lp, hp, partials, place

rng = np.random.default_rng(31)


# 18 menu button: wooden/metal toggle "click-clack"
def ui_click():
    t = t_(0.12)
    out = np.zeros_like(t)
    tk = t_(0.04)
    a = partials(tk, [1300, 2900], [1, .4], [.006, .004]) + 0.6 * bp(rng.standard_normal(len(tk)), 1500, 6000) * env(tk, .0003, .003)
    b = partials(tk, [950, 2100], [1, .4], [.008, .005]) + 0.5 * bp(rng.standard_normal(len(tk)), 1000, 5000) * env(tk, .0003, .003)
    out = place(out, a, 0.0)
    out = place(out, 0.8 * b, 0.035)
    return out


# 19 typewriter: one key strike (randomize pitch in Unity) + carriage bell
def type_key():
    t = t_(0.09)
    strike = bp(rng.standard_normal(len(t)), 1200, 6000) * env(t, .0003, .006)
    body = partials(t, [420, 1150, 2600], [1, .6, .3], [.02, .012, .006])
    slap = lp(rng.standard_normal(len(t)), 800) * env(t, .0005, .01) * .5
    return strike + .7 * body + slap


def type_bell():
    t = t_(0.9)
    out = np.zeros_like(t)
    ding = partials(t_(0.85), [2793, 2793 * 2.4, 2793 * 3.9], [1, .35, .15], [.3, .12, .06])
    out = place(out, 0.8 * ding, 0.0)
    tr = t_(0.25)                                        # carriage return ratchet
    ratchet = np.zeros_like(tr)
    for i in range(9):
        tk = t_(0.015)
        ratchet = place(ratchet, bp(rng.standard_normal(len(tk)), 1500, 5000) * env(tk, .0003, .003) * (1 - i / 12), i * 0.022)
    out = place(out, 0.5 * ratchet, 0.25)
    return out


def make_loop(fn, dur, xf=0.4):
    x = fn(dur + xf + 0.02)
    n, m = int(dur * SR), int(xf * SR)
    loop = x[:n].copy()
    fade = np.linspace(0, 1, m)
    loop[:m] = x[:m] * fade + x[n:n + m] * (1 - fade)
    return loop


# 20 factory ambience: low machine drone + distant periodic presses + hiss (8 s loop)
def factory(dur):
    t = t_(dur)
    drone = sum(a * np.sin(2 * np.pi * f * t + p) for f, a, p in ((55, 1, 0), (110, .5, 1), (165, .25, 2), (82.5, .35, .5)))
    drone *= 0.8 + 0.2 * np.sin(2 * np.pi * 0.5 * t)
    hiss = lp(hp(rng.standard_normal(len(t)), 200), 2500) * 0.25
    out = 0.5 * drone + hiss
    tp = t_(0.5)
    press = (lp(rng.standard_normal(len(tp)), 300) * env(tp, .002, .08) + np.sin(2 * np.pi * 70 * tp) * env(tp, .002, .1)) * .8
    clink = partials(t_(0.3), [880, 1960], [1, .5], [.08, .05]) * .25
    for k in range(int(dur / 1.0) + 1):                  # press every 1 s, clink every 2 s (offset)
        out = place(out, press, k * 1.0)
        if k % 2 == 1:
            out = place(out, clink, k * 1.0 + 0.45)
    return lp(out, 3000)


# 21 projector: 18 fps shutter clatter + motor whir (2 s loop)
def projector(dur):
    t = t_(dur)
    whir = sum(a * np.sin(2 * np.pi * f * t) for f, a in ((120, .5), (240, .3), (360, .15)))
    whir += bp(rng.standard_normal(len(t)), 300, 1200) * .3
    out = 0.35 * whir
    tk = t_(0.03)
    for i in range(int(dur * 18) + 1):
        c = bp(rng.standard_normal(len(tk)), 1500, 6000) * env(tk, .0003, .004) * (0.8 + 0.2 * rng.random())
        c += partials(tk, [2200], [.3], [.004])
        out = place(out, c, i / 18)
    return out


if __name__ == "__main__":
    synth.save("sfx_ui_click.wav", ui_click(), .55)
    synth.save("sfx_typewriter_key.wav", type_key(), .55)
    synth.save("sfx_typewriter_bell.wav", type_bell(), .6)
    for name, fn, dur, peak in (("amb_factory_loop.wav", factory, 8.0, .5), ("amb_projector_loop.wav", projector, 2.0, .45)):
        x = make_loop(fn, dur)
        x = x - x.mean()
        x = x / np.max(np.abs(x)) * peak
        wavfile.write(os.path.join(synth.OUT, name), SR, (x * 32767).astype(np.int16))
    print("ok")
