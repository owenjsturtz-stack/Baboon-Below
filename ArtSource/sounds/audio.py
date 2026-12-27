"""All game audio, synthesised from scratch with numpy."""
import numpy as np, sys, os, wave, math
OUT = sys.argv[1]; SR = 44100; R = np.random.default_rng(7); TAU = 2 * np.pi
def T(d): return np.arange(int(d * SR)) / SR
def nz(d): return R.standard_normal(int(d * SR))
def env(n, a, d, p=2.): t = np.arange(n) / SR; return np.minimum(t / max(a, 1e-4), 1) * np.exp(-np.maximum(t - a, 0) * p / max(d, 1e-3))
def fft_filt(x, f):
    X = np.fft.rfft(x, len(x) * 2 if len(x) < SR * 8 else len(x)); w = np.fft.rfftfreq((len(X) - 1) * 2, 1 / SR); return np.fft.irfft(X * f(w))[:len(x)]
def lp(x, c, o=2): return fft_filt(x, lambda w: 1 / np.sqrt(1 + (w / c)**(2 * o)))
def hp(x, c, o=2): return fft_filt(x, lambda w: 1 / np.sqrt(1 + (c / np.maximum(w, 1))**(2 * o)))
def bp(x, c, q=2.): return fft_filt(x, lambda w: 1 / np.sqrt(1 + (q * (np.maximum(w, 1) / c - c / np.maximum(w, 1)))**2))
def sweep(f0, f1, d, c=1.): t = T(d); k = (t / d)**c; f = f0 * (f1 / f0)**k; return np.sin(TAU * np.cumsum(f) / SR)
def saw(ph): return 2 * (ph % 1) - 1
def mix(*a): n = max(len(x) for x in a); r = np.zeros(n); [r.__iadd__(np.pad(x, (0, n - len(x)))) for x in a]; return r
def at(x, t, n=None): return np.pad(x, (int(t * SR), 0))
def verb(x, d=.8, w=.25, c=4500): n = int(d * SR); ir = lp(R.standard_normal(n) * np.exp(-np.arange(n) / SR * 6.5 / d), c); ir /= np.sqrt((ir**2).sum()); L = len(x) + n; y = np.fft.irfft(np.fft.rfft(x, L) * np.fft.rfft(ir, L), L); return np.pad(x, (0, n)) + y * w
def sat(x, g=1.5): return np.tanh(x * g) / math.tanh(g)
def save(name, x, pk=.85, fade=.01):
    x = np.asarray(x, float); n = int(fade * SR)
    if fade: e = np.linspace(1, 0, n); x[-n:] = (x[-n:].T * e).T
    x = x / max(1e-9, np.abs(x).max()) * pk; st = x.ndim == 2
    with wave.open(f"{OUT}/{name}.wav", "wb") as w: w.setnchannels(2 if st else 1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype("<i2").tobytes())
def fm(f, r, i, d, dec): t = T(d); return np.sin(TAU * f * t + i * np.exp(-t * 5) * np.sin(TAU * f * r * t)) * np.exp(-t * dec)
def metal(f, d, n=9, dec=5, seed=1): q = np.random.default_rng(seed); t = T(d); return sum(np.sin(TAU * f * (1 + k * 1.37 + q.random() * .6) * t + q.random() * 6) * np.exp(-t * dec * (1 + k * .35)) / (1 + k * .5) for k in range(n))
def thud(f0, f1, d, nd=.03, na=.4): return sweep(f0, f1, d, .5) * env(int(d * SR), .002, d, 4) + lp(np.pad(nz(nd) * env(int(nd * SR), .001, nd, 4), (0, int(d * SR) - int(nd * SR))), 2600) * na
def form(f0, vow, d, br=.05, jit=.0):
    """little vocal-tract model for ape calls and roars. f0 and vow may be arrays"""
    t = T(d); n = len(t); f = np.interp(t, np.linspace(0, d, len(f0)), f0) * (1 + jit * lp(nz(d), 30) * 8); ph = np.cumsum(f) / SR; g = saw(ph) * .7 + saw(ph * 1.005) * .3 + nz(d) * br; o = np.zeros(n); V = np.array(vow, float)
    for k, (bw, am) in enumerate(((5, 1.), (8, .65), (12, .3))):
        B = 1024; w = np.hanning(B * 2); c = np.interp(np.arange(0, n + B, B) / SR, np.linspace(0, d, len(V)), V[:, k]); gg = np.pad(g, (B, B * 3)); acc = np.zeros(n + B * 4)
        for i in range(n // B + 2): s = gg[i * B:i * B + B * 2] * w; X = np.fft.rfft(s); fr = np.fft.rfftfreq(B * 2, 1 / SR); acc[i * B:i * B + B * 2] += np.fft.irfft(X / np.sqrt(1 + (bw * (np.maximum(fr, 1) / c[i] - c[i] / np.maximum(fr, 1)))**2)) * am
        o += acc[B:B + n]
    return o
OO, AH, EE, UH = (340, 780, 2400), (800, 1250, 2700), (320, 2200, 3000), (560, 1000, 2500)

def sfx():
    for i, (c, d) in enumerate(((1500, .20), (1150, .24), (1900, .17))): n = nz(d); t = T(d); save(f"swing{i + 1}", bp(n, c, 1.4) * np.sin(np.pi * np.clip(t / d, 0, 1))**2.2, .55)
    d = .38; save("swing_heavy", (bp(nz(d), 520, 1.2) + bp(nz(d), 240, 2) * 1.2) * np.sin(np.pi * T(d) / d)**2, .7)
    for i in range(3): save(f"hit{i + 1}", sat(mix(thud(190 - i * 18, 58, .20, .05, .9), bp(nz(.09), 900 + 250 * i, 1.2) * env(int(.09 * SR), .001, .05, 4) * .8), 2.2), .92)
    save("hit_heavy", sat(mix(thud(150, 38, .42, .07, 1.), lp(nz(.25), 700) * env(int(.25 * SR), .001, .16, 4) * .6), 2.6)); save("hit_bone", mix(*[at(fm(620 + 210 * k, 1.41, 1.2, .09, 42) * .7, k * .022) for k in range(4)], thud(170, 70, .16, .03, .5)), .85); save("hit_rock", mix(thud(130, 52, .22, .06, .8), hp(nz(.16), 1800) * env(int(.16 * SR), .001, .05, 3) * .5, metal(880, .12, 4, 30) * .15), .9)
    save("bonk", verb(mix(fm(392, 2.76, .9, .34, 15), fm(784, 1.5, .5, .2, 26) * .4, thud(210, 120, .08, .02, .4)), .35, .16), .9); save("crit", verb(mix(sat(thud(210, 46, .32, .05, 1.), 2.4), metal(1320, .5, 6, 9, 3) * .22, at(hp(nz(.12), 3000) * env(int(.12 * SR), .001, .05), .0) * .5), .5, .2)); save("parry", verb(mix(metal(1050, 1.1, 10, 5.5, 5), hp(nz(.05), 4000) * env(int(.05 * SR), .001, .02) * 1.4), .8, .25), .8)
    save("slap", mix(hp(nz(.07), 1400) * env(int(.07 * SR), .0006, .022, 3), thud(260, 120, .07, .01, .2) * .5), .85); save("palm", mix(thud(150, 88, .07, .02, .5), bp(nz(.05), 700, 1) * env(int(.05 * SR), .001, .02) * .5), .6); save("jump", bp(nz(.30), 700, .9) * np.sin(np.pi * np.clip(T(.30) / .30, 0, 1))**1.6 * np.linspace(.5, 1, int(.30 * SR)), .5)
    save("slam", verb(sat(mix(thud(120, 27, .85, .10, 1.), lp(nz(.7), 420) * env(int(.7 * SR), .003, .42, 3) * .9, *[at(hp(nz(.03), 1500) * env(int(.03 * SR), .001, .012) * .3, .05 + R.random() * .35) for _ in range(14)]), 2.4), .9, .22)); save("clap", verb(sat(mix(hp(nz(.10), 900) * env(int(.10 * SR), .0006, .03, 3) * 1.3, bp(nz(1.), 160, .8) * env(SR, .004, .5, 3), thud(90, 34, .8, .02, .3)), 2.), 1.2, .3))
    save("grab", mix(bp(nz(.07), 1700, 1.5) * env(int(.07 * SR), .004, .03), thud(210, 140, .05, .01, .2) * .4), .5); save("throw", bp(nz(.26), 1250, 1.1) * np.sin(np.pi * T(.26) / .26)**1.4, .55); save("catch", mix(thud(240, 130, .09, .02, .7), at(hp(nz(.04), 2500) * env(int(.04 * SR), .001, .015), .0) * .5), .7)
    pl = lambda f, d=.5, dec=9: fm(f, 3.99, .7, d, dec) + fm(f * 2, 1., .1, d, dec * 1.6) * .3
    for i, f in enumerate((784, 880, 988)): save(f"banana{i + 1}", mix(pl(f, .22, 17), at(pl(f * 1.5, .26, 15), .055)), .55)
    save("golden", verb(mix(*[at(pl(f, .9, 5) * .7, i * .075) for i, f in enumerate((784, 988, 1175, 1568, 1976))]), 1.2, .35), .75); save("heal", verb(mix(*[at(np.sin(TAU * f * T(.7)) * env(int(.7 * SR), .06, .5, 2.5), i * .09) for i, f in enumerate((392, 494, 587, 784))]), .9, .35), .65)
    save("chest", verb(mix(lp(saw(np.cumsum(np.interp(T(.55), [0, .3, .55], [62, 95, 80])) / SR), 900) * env(int(.55 * SR), .05, .4, 2) * .5, at(thud(150, 60, .2, .03, .8), .5), *[at(pl(f, .8, 6) * .5, .55 + i * .07) for i, f in enumerate((523, 659, 784, 1047, 1319))]), 1., .3), .8); save("door_open", verb(mix(lp(nz(1.3), 260) * env(int(1.3 * SR), .15, .9, 1.5) * (1 + .5 * np.sin(TAU * 13 * T(1.3))), at(thud(95, 40, .35, .05, .7), 1.1)), .7, .25), .75)
    save("door_lock", verb(sat(mix(thud(110, 36, .5, .06, .9), at(thud(90, 34, .5, .06, .8), .13), metal(210, .9, 7, 6, 8) * .3), 2.), .9, .3)); save("boon", verb(mix(*[at(pl(f, 1.4, 3.4) * .55, i * .06) for i, f in enumerate((294, 440, 587, 740, 880, 1175))], bp(nz(1.1), 3800, 1.2) * np.sin(np.pi * T(1.1) / 1.1)**2 * .25), 1.6, .4), .8); save("upgrade", verb(mix(metal(740, .5, 7, 9, 11) * .5, at(metal(740, .5, 7, 9, 11) * .5, .22), at(metal(990, 1., 7, 6, 11) * .6, .44), *[at(pl(f, .9, 5) * .5, .55 + i * .06) for i, f in enumerate((587, 880, 1175))]), .9, .3), .8)
    save("buy", mix(pl(1047, .2, 18), at(pl(1319, .2, 18), .06), at(pl(1568, .4, 10), .12), hp(nz(.12), 5000) * env(int(.12 * SR), .001, .05) * .3), .6); save("deny", mix(lp(saw(T(.16) * 155), 900) * env(int(.16 * SR), .004, .12), at(lp(saw(T(.22) * 116), 900) * env(int(.22 * SR), .004, .17), .15)), .5); save("click", mix(thud(330, 190, .06, .012, .6), pl(660, .08, 40) * .3), .6); save("tick", pl(1200, .05, 60), .35)
    save("hurt1", verb(mix(form([330, 420, 260], [UH, AH, UH], .30, .10), thud(140, 60, .16, .03, .6) * .5), .3, .1), .8); save("hurt2", verb(mix(form([390, 470, 300], [UH, EE, UH], .26, .10), thud(150, 60, .16, .03, .6) * .5), .3, .1), .8); save("death", verb(form([470, 560, 380, 220, 130], [AH, AH, UH, OO, OO], 1.1, .10, .01) * env(int(1.1 * SR), .02, 1.0, 1.4), .9, .3), .85)
    save("ooh", verb(mix(*[at(form([260, 370, 330], [OO, OO, OO], .17, .06), i * .21) * (.7 + .15 * i) for i in range(3)], at(form([430, 620, 510], [AH, AH, AH], .30, .10), .66)), .4, .14), .8); save("cheer", verb(mix(*[at(form([430 + 30 * k, 640 + 25 * k, 500], [AH, EE if k % 2 else AH, AH], .20, .10), k * .15) for k in range(5)]), .5, .18), .85); save("revive", verb(mix(form([300, 420, 560, 700], [OO, AH, AH, EE], .55, .08), *[at(pl(f, .9, 5) * .4, .2 + i * .07) for i, f in enumerate((440, 587, 740, 880, 1175))]), .9, .3), .8)
    save("gloop_hop", mix(sweep(150, 420, .16, 1.4) * env(int(.16 * SR), .01, .12), bp(nz(.12), 900, 3) * env(int(.12 * SR), .01, .06) * .5), .55); save("gloop_die", mix(*[at(sweep(500 - 60 * k, 110, .13, .7) * env(int(.13 * SR), .003, .09) * .6, k * .045) for k in range(6)], lp(nz(.3), 1400) * env(int(.3 * SR), .002, .12) * .6), .8); save("rattle", mix(*[at(fm(540 + R.random() * 520, 1.41, 1., .06, 55) * (.4 + .5 * R.random()), i * .034 + R.random() * .02) for i in range(12)]), .6)
    save("bone_break", mix(*[at(fm(420 + R.random() * 700, 1.41, 1.6, .10, 36) * (.5 + .5 * R.random()), R.random()**1.6 * .42) for _ in range(20)], thud(140, 55, .2, .04, .7)), .85); save("bat", verb(form([1500, 2300, 1700, 1250], [EE, EE, EE, EE], .28, .25, .02), .3, .15), .5); save("flap", lp(nz(.13), 800) * np.sin(np.pi * T(.13) / .13)**2, .4); save("spore_shoot", mix(sweep(190, 90, .18, .6) * env(int(.18 * SR), .004, .12), bp(nz(.2), 600, 1) * env(int(.2 * SR), .005, .09) * .6), .7); save("spore_pop", mix(sweep(320, 70, .16, .5) * env(int(.16 * SR), .002, .1), bp(nz(.35), 1700, .8) * env(int(.35 * SR), .004, .16) * .6), .7)
    save("snort", mix(form([95, 130, 80], [UH, AH, UH], .42, .5, .02), lp(nz(.4), 900) * env(int(.4 * SR), .03, .22) * .5), .8); save("charge", lp(nz(.9), 330) * (.55 + .45 * np.sign(np.sin(TAU * 9 * T(.9)))) * env(int(.9 * SR), .08, .9, .8), .8); t = T(1.0); save("stun", mix(*[at(pl(f, .4, 9) * .5, i * .11) for i, f in enumerate((1175, 988, 1175, 988, 1175, 988))]) , .45); save("fuse", hp(nz(1.6), 3200) * (.6 + .4 * lp(nz(1.6), 25) * 20).clip(.1, 1.4) * np.linspace(.5, 1, int(1.6 * SR)), .45)
    save("explode", verb(sat(mix(thud(130, 24, 1.1, .14, 1.), lp(nz(1.2), 900) * env(int(1.2 * SR), .002, .5, 3), hp(nz(.12), 1200) * env(int(.12 * SR), .001, .05) * .7), 3.), 1.1, .25), .97); save("hex_cast", verb(mix(fm(220, 1.5, 4, .7, 4) * np.linspace(.3, 1, int(.7 * SR)), sweep(280, 940, .6, 1.5) * env(int(.6 * SR), .2, .4) * .4), .8, .35), .65); save("hex_port", verb(mix(sweep(1300, 130, .4, .7) * env(int(.4 * SR), .02, .32) * .6, bp(nz(.45), 2200, 1.) * np.sin(np.pi * T(.45) / .45)**2 * .6), .8, .35), .65)
    save("spider", hp(nz(.4), 2200) * (np.sin(TAU * 42 * T(.4)) > -.2) * env(int(.4 * SR), .02, .26), .5); save("skitter", mix(*[at(hp(nz(.012), 1500) * env(int(.012 * SR), .001, .004) * (.5 + .5 * R.random()), i * .031) for i in range(9)]), .4); save("spawn", verb(mix(sweep(70, 240, .75, 1.8) * env(int(.75 * SR), .3, .4) * .8, bp(nz(.8), 500, 1.) * np.linspace(0, 1, int(.8 * SR))**2 * .6, at(thud(180, 60, .2, .04, .7), .72)), .6, .25), .7); save("poof", mix(lp(nz(.4), 1500) * env(int(.4 * SR), .006, .17, 3), sweep(260, 90, .2, .6) * env(int(.2 * SR), .003, .12) * .6), .7)
    save("fire_cast", mix(bp(nz(.55), 650, .7) * env(int(.55 * SR), .03, .3, 2.5), sweep(140, 330, .3, 1.2) * env(int(.3 * SR), .02, .2) * .4), .75); save("fire_hit", verb(sat(mix(thud(150, 40, .4, .07, .9), lp(nz(.6), 1200) * env(int(.6 * SR), .003, .26)), 2.), .5, .18), .85); save("ice_cast", verb(mix(*[at(fm(1568 * (1 + k * .19), 2.4, .8, .3, 13) * .5, k * .03) for k in range(5)], hp(nz(.25), 5000) * env(int(.25 * SR), .02, .12) * .3), .6, .3), .6); save("ice_hit", verb(mix(*[at(fm(1200 + R.random() * 2600, 2.7, 1.4, .18, 26) * (.3 + .5 * R.random()), R.random()**2 * .22) for _ in range(16)], hp(nz(.1), 3000) * env(int(.1 * SR), .001, .04)), .5, .2), .75)
    def zap(d): t = T(d); return sat(hp(saw(np.cumsum(90 + 60 * np.sign(lp(nz(d), 260))) / SR) * .6 + nz(d) * .7, 700) * (np.abs(lp(nz(d), 70)) * 14).clip(.1, 1.2) * env(len(t), .001, d * .6, 2.4), 2.)
    save("zap", zap(.28), .6); save("thunder", verb(mix(zap(.5) * .9, sat(thud(110, 28, 1.3, .1, 1.), 2.), lp(nz(1.6), 380) * env(int(1.6 * SR), .01, .8, 2.4)), 1.4, .3)); save("arrow", mix(bp(nz(.14), 2100, 1.4) * env(int(.14 * SR), .002, .06), pl(196, .22, 16) * .7), .6); save("spikes", mix(metal(1700, .35, 7, 13, 21) * .6, hp(nz(.09), 2600) * env(int(.09 * SR), .001, .035)), .6); save("axe", bp(nz(.7), 360, 1.3) * np.sin(np.pi * T(.7) / .7)**3, .7); save("flame", lp(nz(1.1), 1300) * env(int(1.1 * SR), .06, .9, 1.2), .65); save("sizzle", hp(nz(.6), 2600) * env(int(.6 * SR), .01, .32), .6); save("bounce", mix(sweep(130, 520, .32, .6) * env(int(.32 * SR), .003, .24), sweep(260, 1040, .32, .6) * env(int(.32 * SR), .003, .16) * .3), .75); save("break_wood", mix(*[at(fm(180 + R.random() * 500, 1.7, 2.2, .09, 40) * (.4 + .6 * R.random()), R.random()**2 * .2) for _ in range(11)], lp(nz(.16), 1700) * env(int(.16 * SR), .001, .07)), .85); save("break_pot", mix(*[at(fm(900 + R.random() * 2100, 1.9, 1.6, .14, 30) * (.3 + .6 * R.random()), R.random()**2 * .24) for _ in range(15)], hp(nz(.1), 1800) * env(int(.1 * SR), .001, .04)), .8)
    save("roar_golem", verb(sat(mix(form([46, 74, 58, 40], [OO, AH, UH, OO], 1.9, .55, .03) * env(int(1.9 * SR), .16, 1.6, 1.3), lp(nz(1.9), 210) * env(int(1.9 * SR), .2, 1.4, 1.5) * .8), 2.6), 1.3, .3), .95); save("roar_worm", verb(sat(mix(form([150, 260, 190, 90], [EE, AH, AH, UH], 1.7, .7, .03) * env(int(1.7 * SR), .08, 1.4, 1.4), form([75, 130, 95, 45], [AH, AH, UH, OO], 1.7, .4, .03) * .8), 2.6), 1.2, .3), .95); save("roar_king", verb(sat(mix(form([190, 330, 430, 300, 160], [OO, AH, AH, AH, UH], 1.6, .4, .02) * env(int(1.6 * SR), .05, 1.4, 1.3), form([95, 165, 215, 150, 80], [OO, AH, AH, AH, UH], 1.6, .4, .02) * .8), 2.8), 1.2, .3), .95); save("stomp", verb(sat(thud(95, 26, .6, .08, .9), 2.2), .8, .25), .9)

# ---------- music
def nf(m): return 440 * 2**((m - 69) / 12)
class Song:
    def __init__(s, bpm, bars, name): s.b = 60 / bpm; s.n = int(round(bars * 4 * s.b * SR)); s.L = np.zeros((s.n, 2)); s.S = np.zeros((s.n, 2)); s.bars = bars; s.name = name; s.r = np.random.default_rng(len(name) * 31 + bars)
    def put(s, beat, x, g=1., pan=0., send=.25):
        i = (int(beat * s.b * SR) + np.arange(len(x))) % s.n; l, r = math.cos((pan + 1) * math.pi / 4) * g, math.sin((pan + 1) * math.pi / 4) * g
        np.add.at(s.L[:, 0], i, x * l); np.add.at(s.L[:, 1], i, x * r); np.add.at(s.S[:, 0], i, x * l * send); np.add.at(s.S[:, 1], i, x * r * send)
    def done(s, d=1.8, w=.9, c=3800, drive=1.3, pk=.8):
        o = np.zeros_like(s.L)
        for k in (0, 1): n = min(int(d * SR), s.n); ir = np.zeros(s.n); q = R.standard_normal(n) * np.exp(-np.arange(n) / SR * 6.5 / d); ir[:n] = lp(q, c); ir /= np.sqrt((ir**2).sum()); o[:, k] = s.L[:, k] + np.fft.irfft(np.fft.rfft(s.S[:, k]) * np.fft.rfft(ir), s.n) * w
        o /= np.abs(o).max(); save(s.name, sat(o, drive), pk, 0); print(s.name, round(s.n / SR, 1), "s", flush=True)
C_ = {}
def ins(k, *a):
    key = (k,) + a
    if key not in C_: C_[key] = globals()["i_" + k](*a)
    return C_[key]
def i_marimba(m): f = nf(m); t = T(.7); return (np.sin(TAU * f * t) * np.exp(-t * 7) + .32 * np.sin(TAU * f * 3.93 * t) * np.exp(-t * 22) + .1 * np.sin(TAU * f * 9.1 * t) * np.exp(-t * 48)) * np.minimum(t / .002, 1)
def i_kalimba(m): f = nf(m); t = T(1.3); return (np.sin(TAU * f * t) * np.exp(-t * 3.6) + .22 * np.sin(TAU * f * 5.42 * t) * np.exp(-t * 13) + .1 * np.sin(TAU * f * 2.01 * t) * np.exp(-t * 6)) * np.minimum(t / .003, 1)
def i_bell(m): f = nf(m); t = T(2.6); return (np.sin(TAU * f * t + 1.8 * np.exp(-t * 3) * np.sin(TAU * f * 3.5 * t)) * np.exp(-t * 2.1)) * np.minimum(t / .003, 1)
def i_djb(): return thud(125, 58, .32, .02, .5)
def i_djt(): return thud(265, 205, .16, .02, .7) * .8
def i_djs(): return mix(hp(nz(.09), 1100) * env(int(.09 * SR), .0008, .03, 3), thud(380, 300, .08, .01, .3) * .5) * .7
def i_taiko(): return sat(mix(thud(96, 40, .75, .05, .8), lp(nz(.3), 500) * env(int(.3 * SR), .002, .13) * .4), 1.6)
def i_shake(d=.06): return hp(nz(d), 5200) * np.sin(np.pi * T(d) / d)**1.5 * .5
def i_anvil(): return metal(690, .9, 9, 7, 33) * .3 + hp(nz(.02), 4000) * env(int(.02 * SR), .0006, .006)[:int(.02 * SR)].sum() * 0 if False else metal(690, .9, 9, 7, 33) * .3
def i_hat(): return hp(nz(.05), 7500) * env(int(.05 * SR), .0008, .018, 3) * .5
def i_snare(): return mix(bp(nz(.2), 1900, .6) * env(int(.2 * SR), .001, .075, 3), thud(240, 170, .1, .01, .3) * .6)
def i_bass(m, d): f = nf(m); t = T(d); return lp(saw(t * f) * .6 + np.sin(TAU * f * t) * .8, 520) * np.minimum(t / .005, 1) * np.exp(-t * 2.4 / d) * np.minimum((d - t) / .03, 1).clip(0)
def i_growl(m, d): f = nf(m); t = T(d); return sat(lp(saw(t * f) + saw(t * f * 1.008) + saw(t * f * .5), 780) * .8, 2.4) * np.minimum(t / .006, 1) * np.exp(-t * 1.6 / d) * np.minimum((d - t) / .03, 1).clip(0) * .6
def i_pad(ms, d, c=900): t = T(d + .8); x = sum(saw(t * nf(m) * (1 + e)) for m in ms for e in (-.004, .0, .0045)); return lp(x, c) * np.minimum(t / (d * .35), 1) * np.minimum((d + .8 - t) / .9, 1).clip(0) / len(ms) * .5
def i_flute(m, d): t = T(d + .1); f = nf(m) * (1 + .006 * np.sin(TAU * 5.2 * t) * np.minimum(t / .3, 1)); p = TAU * np.cumsum(f) / SR; return (np.sin(p) + .28 * np.sin(2 * p) + .08 * np.sin(3 * p) + bp(nz(d + .1), nf(m) * 2, 3) * .10) * np.minimum(t / .05, 1) * np.minimum((d + .1 - t) / .09, 1).clip(0) * .5
def i_choir(m, d): t = T(d + .5); x = sum(form([nf(m) * (1 + e)] * 2, [AH, OO], d + .5, .03, .001) for e in (-.006, 0, .007)); return lp(x, 2200) * np.minimum(t / .22, 1) * np.minimum((d + .5 - t) / .5, 1).clip(0) * .5
def i_horn(m, d): f = nf(m); t = T(d + .1); b = np.minimum(t / .09, 1); return lp(saw(t * f) + saw(t * f * 1.003), 1500) * b * np.minimum((d + .1 - t) / .1, 1).clip(0) * .5
def perc(s, bar, pat, g=1.):
    """pat: {instrument: 16 step string}"""
    for k, p in pat.items():
        for i, c in enumerate(p):
            if c != ".": s.put(bar * 4 + i * .25 + (s.r.random() - .5) * .012, ins(*(k if isinstance(k, tuple) else (k,))), g * {"x": .8, "X": 1.05, "o": .45}[c], (s.r.random() - .5) * .5, .18)
def arp(s, bar, inst, ch, pat, g=.5, up=0, pan=.3):
    for i, c in enumerate(pat):
        if c != ".": k = int(c, 16); m = ch[k % len(ch)] + 12 * (k // len(ch)) + up; s.put(bar * 4 + i * .25, ins(inst, m), g * (.85 + .3 * s.r.random()), pan * (1 if i % 2 else -1), .35)
def line(s, bar, inst, notes, g=.5, pan=0., send=.45):
    for b, m, d in notes: s.put(bar * 4 + b, ins(inst, m, round(d * s.b, 3)), g, pan, send)

def music():
    Dm, Bb, Gm, Am, F_, C, A7 = [62, 65, 69], [58, 62, 65], [55, 58, 62], [57, 60, 64], [53, 57, 60], [60, 64, 67], [57, 61, 64]
    s = Song(86, 16, "m_camp"); prog = [[60, 64, 67, 71], [57, 60, 64, 67], [53, 57, 60, 64], [55, 59, 62, 65]]
    for b in range(16):
        ch = prog[b % 4]; s.put(b * 4, ins("pad", tuple(c - 12 for c in ch[:3]), 4 * s.b), .32, 0, .4); arp(s, b, "kalimba", ch, ("0.2.3.2.4.3.2.1.", "0..2.3..4.2.3...", "0.3.2.4.3.2.5.3.", "0..3..2...4.3...")[b % 4], .46, 12); s.put(b * 4, ins("bass", ch[0] - 24, 1.6), .55, 0, .05); s.put(b * 4 + 2.5, ins("bass", ch[2] - 24, .9), .42, 0, .05)
        perc(s, b, {"djb": "x.....o.x.......", "djt": "....o.....o...o.", "shake": "o.xoo.xoo.xoo.xo"}, .5)
        if b >= 8: line(s, b, "flute", [[(0, 79, 1.5), (1.5, 76, .5), (2, 74, 1), (3, 76, 1)], [(0, 72, 2.5), (3, 74, 1)], [(0, 76, 1.5), (1.5, 74, .5), (2, 72, 1), (3, 69, 1)], [(0, 71, 1), (1, 74, 2.5)]][b % 4], .30, .2)
    s.done(1.8, .8)
    s = Song(104, 16, "m_crypt_a"); prog = [Dm, Dm, Bb, A7]
    for b in range(16):
        ch = prog[(b // 2) % 4]; b % 2 or s.put(b * 4, ins("pad", tuple(c - 12 for c in ch), 8 * s.b, 520), .5, 0, .5); arp(s, b, "marimba", ch, ("0...2.....3.....", "0..1....4...2...", "..0...3...2.....", "0...4...3..2....")[b % 4], .40, 0); b % 4 == 3 and arp(s, b, "bell", ch, "........5.......", .20, 12, .6); perc(s, b, {"taiko": "x..............." if b % 2 == 0 else "..........o.....", "shake": "....o.......o..."}, .55); s.put(b * 4, ins("bass", ch[0] - 24, 3.4 * s.b), .5, 0, .1)
    s.done(2.6, 1.0)
    s = Song(104, 16, "m_crypt_b")
    for b in range(16):
        ch = prog[(b // 2) % 4]; perc(s, b, {"taiko": "X.....x.X.....x.", "djb": "..x.x....x..x...", "djt": "x..x..x..x..x.xx" if b % 4 == 3 else "...x..x....x..x.", "djs": "....X.......X...", "shake": "xoxoxoxoxoxoxoxo"}, .72)
        for i, c in enumerate("0.0..0.20.0..3.2"): c != "." and s.put(b * 4 + i * .25, ins("growl", ch[int(c) % 3] - 24, .23), .46, 0, .06)
        arp(s, b, "marimba", ch, ("0.2.3.2.0.2.4.2.", "0.2.3.4.3.2.1.2.")[b % 2], .42, 12); b >= 8 and line(s, b, "horn", [[(0, 62, 1.4), (1.5, 65, .5), (2, 64, 2)], [(0, 62, 1), (1, 60, 1), (2, 57, 2)], [(0, 58, 1.4), (1.5, 62, .5), (2, 65, 2)], [(0, 64, 1), (1, 61, 1), (2, 57, 2)]][b % 4], .34)
    s.done(1.5, .7, drive=1.8)
    E5, G5, A5, B5 = [52, 55, 59], [55, 59, 62], [57, 60, 64], [59, 63, 66]; prog = [E5, E5, A5, B5]
    s = Song(112, 16, "m_forge_a")
    for b in range(16):
        ch = prog[(b // 2) % 4]; b % 2 or s.put(b * 4, ins("pad", tuple(c - 12 for c in ch), 8 * s.b, 420), .55, 0, .45); perc(s, b, {"anvil": "....x......o...." if b % 2 else "....x...........", "taiko": "x.......o.......", "hat": "..o...o...o...o."}, .6); s.put(b * 4, ins("bass", ch[0] - 24, 1.8 * s.b), .6, 0, .08); s.put(b * 4 + 2.5, ins("bass", ch[0] - 24, .9 * s.b), .45, 0, .08); arp(s, b, "marimba", ch, ("0.....2...3.....", "....0...2...1...")[b % 2], .34, 0)
    s.done(2.2, .9)
    s = Song(112, 16, "m_forge_b")
    for b in range(16):
        ch = prog[(b // 2) % 4]; perc(s, b, {"taiko": "X..x..x.X..x..x.", "snare": "....X.......X..o", "anvil": "..x...x...x...x." if b % 2 else "..x.......x..x..", "hat": "xxoxxxoxxxoxxxox", "djb": "x...x...x...x..x"}, .7)
        for i, c in enumerate("00.00.2.00.00.32"): c != "." and s.put(b * 4 + i * .25, ins("growl", ch[int(c) % 3] - 24, .2), .5, 0, .05)
        b >= 4 and line(s, b, "horn", [[(0, 64, .9), (1, 67, .9), (2, 66, 1.9)], [(0, 64, .9), (1, 62, .9), (2, 59, 1.9)], [(0, 60, .9), (1, 64, .9), (2, 69, 1.9)], [(0, 66, .9), (1, 63, .9), (2, 59, 1.9)]][b % 4], .36); b >= 8 and arp(s, b, "marimba", ch, "0.3.2.3.4.3.2.3.", .36, 12)
    s.done(1.3, .6, drive=2.)
    prog = [[57, 61, 64, 68], [54, 57, 61, 64], [50, 54, 57, 61], [52, 56, 59, 63]]
    s = Song(96, 16, "m_crystal_a")
    for b in range(16):
        ch = prog[(b // 2) % 4]; b % 2 or s.put(b * 4, ins("pad", tuple(ch), 8 * s.b, 1100), .42, 0, .6); arp(s, b, "bell", ch, ("0...3...5...2...", "..4...2...6...3.", "0..2..4..6..4..2", "1...5.....3.....")[b % 4], .26, 12, .7); b % 4 == 0 and s.put(b * 4, ins("choir", ch[0], 7 * s.b), .16, 0, .7); s.put(b * 4, ins("bass", ch[0] - 24, 3.2 * s.b), .42, 0, .1); perc(s, b, {"shake": "..o...o...o...o.", "djt": "..........o....."}, .4)
    s.done(3.2, 1.2, 6500)
    s = Song(96, 16, "m_crystal_b")
    for b in range(16):
        ch = prog[(b // 2) % 4]; perc(s, b, {"taiko": "X.....x...x.x...", "djb": "x..x..x..x..x.x.", "snare": "....x.......x...", "hat": "xoxoxoxoxoxoxoxo", "djs": "..............xx" if b % 4 == 3 else "................"}, .68); arp(s, b, "kalimba", ch, "0213243524354657", .34, 12, .5)
        for i, c in enumerate("0..0..0.0..0..2."): c != "." and s.put(b * 4 + i * .25, ins("growl", ch[int(c) % 4] - 24, .26), .42, 0, .06)
        b >= 8 and line(s, b, "flute", [[(0, 80, 1), (1, 76, 1), (2, 81, 2)], [(0, 80, 1), (1, 78, 1), (2, 76, 2)], [(0, 78, 1), (1, 81, 1), (2, 85, 2)], [(0, 83, 1), (1, 80, 1), (2, 78, 2)]][b % 4], .30, .1)
    s.done(1.8, .8, 6000, 1.7)
    prog = [Dm, Dm, Bb, C, Dm, Gm, Bb, A7]; s = Song(148, 24, "m_boss")
    for b in range(24):
        ch = prog[(b // 2) % 8] if b < 16 else prog[b % 8]; perc(s, b, {"taiko": "X...X...X...X.x." if b % 4 < 3 else "X.x.X.x.XxXxXxXx", "snare": "....X.......X...", "djt": "..x..x..x..x..xx", "djb": "x..x..x.x..x..x.", "hat": "x.x.x.x.x.x.x.x."}, .72)
        for i, c in enumerate("0.00.00.0.00.020"): c != "." and s.put(b * 4 + i * .25, ins("growl", ch[int(c) % 3] - 24, .17), .5, 0, .04)
        arp(s, b, "marimba", ch, "0324032403240324" if b % 2 else "0.3.2.4.0.3.2.4.", .32, 12); line(s, b, "horn", [[(0, ch[0], 1.9), (2, ch[1], 1.9)], [(0, ch[2], 1.4), (1.5, ch[1], .5), (2, ch[0], 1.9)]][b % 2], .36); b >= 8 and b % 2 == 0 and s.put(b * 4, ins("choir", ch[0] + 12, 7 * s.b), .22, 0, .6)
    s.done(1.3, .6, drive=2.2)
    def sting(name, seq, d): s = Song(120, 4, name); [s.put(b, ins(i, m, dd) if i in ("horn", "choir", "flute") else ins(i, m) if i not in ("taiko", "snare", "djs") else ins(i), g, p, .4) for b, i, m, dd, g, p in seq]; s.done(1.6, .8)
    sting("j_clear", [(0, "marimba", 74, 0, .7, -.2), (.25, "marimba", 77, 0, .7, .2), (.5, "marimba", 81, 0, .7, -.2), (.75, "marimba", 86, 0, .8, .2), (0, "taiko", 0, 0, .9, 0), (.75, "taiko", 0, 0, .9, 0), (.75, "bell", 74, 0, .4, 0)], 2); sting("j_win", [(i * .33, "horn", m, .30, .5, 0) for i, m in enumerate((62, 62, 62))] + [(1, "horn", 69, 1.2, .6, -.2), (1, "horn", 66, 1.2, .5, .2), (2, "horn", 67, .4, .5, 0), (2.5, "horn", 71, .4, .5, 0), (3, "horn", 74, 2.2, .7, 0), (3, "horn", 69, 2.2, .5, .3), (3, "horn", 66, 2.2, .5, -.3), (3, "choir", 74, 2.2, .3, 0)] + [(b, "taiko", 0, 0, .9, 0) for b in (0, 1, 2, 3, 3.5)], 3)
    sting("j_lose", [(0, "horn", 62, .6, .5, 0), (.75, "horn", 61, .6, .5, 0), (1.5, "horn", 60, .6, .5, 0), (2.25, "horn", 57, 1.6, .6, 0), (2.25, "choir", 57, 1.6, .3, 0), (0, "taiko", 0, 0, .8, 0), (2.25, "taiko", 0, 0, 1., 0)], 3); sting("j_boss", [(0, "taiko", 0, 0, 1., 0), (.5, "taiko", 0, 0, .7, 0), (.75, "taiko", 0, 0, .7, 0), (1, "taiko", 0, 0, 1.1, 0), (1, "horn", 50, 1.8, .7, -.2), (1, "horn", 56, 1.8, .6, .2), (1, "choir", 62, 1.8, .4, 0)], 3)
def ambient():
    def loop(name, d, f): n = int(d * SR); x = np.zeros((n, 2)); f(x, n); save(name, x, .6, 0); print(name, flush=True)
    def circ(n, c, o=1, lo=0): X = np.fft.rfft(R.standard_normal(n)); w = np.fft.rfftfreq(n, 1 / SR); y = np.fft.irfft(X / np.sqrt(1 + (w / c)**(2 * o)) * (1 if not lo else 1 / np.sqrt(1 + (lo / np.maximum(w, 1))**2)), n); return y / y.std()
    def add(x, t, s, g, p): i = (int(t * SR) + np.arange(len(s))) % len(x); np.add.at(x[:, 0], i, s * g * (1 - p) / 1.); np.add.at(x[:, 1], i, s * g * p)
    def crypt(x, n):
        sw = 1 + .5 * np.sin(TAU * np.arange(n) / n * 3); x[:, 0] += circ(n, 160, 1) * .10 * sw; x[:, 1] += circ(n, 160, 1) * .10 * sw[::-1]
        for _ in range(13): add(x, R.random() * n / SR, verb(sweep(900 + R.random() * 900, 1500 + R.random() * 700, .05, .5) * env(int(.05 * SR), .002, .03), 1.4, .8, 3000), .5, R.random())
    def forge(x, n):
        for k in (0, 1): x[:, k] += circ(n, 90, 2) * .20 + circ(n, 700, 1, 200) * .03
        for _ in range(90): add(x, R.random() * n / SR, hp(nz(.01), 1500) * env(int(.01 * SR), .0008, .003), .3 + R.random() * .6, R.random())
    def cryst(x, n):
        t = np.arange(n) / SR
        for f in (110, 165, 220.5, 330): f = round(f * n / SR) * SR / n; x[:, 0] += np.sin(TAU * f * t) * .05 * (1 + .6 * np.sin(TAU * t * SR / n * 2)); x[:, 1] += np.sin(TAU * f * t + 1) * .05 * (1 + .6 * np.cos(TAU * t * SR / n * 3))
        for _ in range(16): add(x, R.random() * n / SR, verb(fm(1400 + R.random() * 2400, 2.76, .5, 1.2, 4), 1.8, .8, 7000), .09, R.random())
    def camp(x, n):
        for k in (0, 1): x[:, k] += circ(n, 500, 1, 150) * .03
        for c, f in ((0, 4300), (1, 4750), (.6, 3900)):
            t = R.random() * .4
            while t < n / SR: s = np.sin(TAU * f * T(.16)) * (np.sin(TAU * 31 * T(.16)) > 0) * np.sin(np.pi * T(.16) / .16); add(x, t, s, .07, c); t += .55 + R.random() * .3
        for _ in range(110): add(x, R.random() * n / SR, hp(nz(.012), 1200) * env(int(.012 * SR), .0008, .003), .2 + R.random() * .5, .5)
    for a in (("a_crypt", 16, crypt), ("a_forge", 14, forge), ("a_crystal", 16, cryst), ("a_camp", 16, camp)): loop(*a)
sfx(); print("sfx", len(os.listdir(OUT)), flush=True); ambient(); music()
