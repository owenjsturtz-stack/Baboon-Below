"""More sounds for the castle, the new enemies and the frozen palace. Uses the instruments of audio.py."""
import os
_src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "audio.py"), encoding="utf8").read(); exec(_src[:_src.rindex("sfx(); print(")])
R = np.random.default_rng(23)
pl = lambda f, d=.5, dec=9: fm(f, 3.99, .7, d, dec) + fm(f * 2, 1., .1, d, dec * 1.6) * .3
def sfx2():
    save("cannon", verb(sat(mix(thud(170, 42, .45, .05, 1.), lp(nz(.3), 1100) * env(int(.3 * SR), .001, .14, 4) * .8, at(sweep(300, 900, .18, 1.3) * env(int(.18 * SR), .01, .12) * .35, .03)), 2.4), .4, .14), .9)
    save("splat", mix(bp(nz(.22), 500, 1.1) * env(int(.22 * SR), .002, .10, 3), sweep(420, 90, .16, .6) * env(int(.16 * SR), .002, .09) * .7, *[at(sweep(700 + 200 * k, 200, .05) * env(int(.05 * SR), .002, .03) * .4, .05 + k * .035) for k in range(4)]), .8)
    save("armor", mix(*[at(metal(520 + 190 * k, .35, 7, 13, 40 + k) * (.7 - .15 * k), k * .055) for k in range(4)], bp(nz(.16), 2600, 1.) * env(int(.16 * SR), .004, .07) * .5, thud(170, 90, .12, .02, .4) * .6), .7)
    save("lever", verb(mix(*[at(mix(metal(330 + 40 * k, .12, 6, 34, 60 + k) * .5, hp(nz(.02), 1500) * env(int(.02 * SR), .001, .008)), k * .06) for k in range(4)], at(sat(mix(thud(140, 46, .35, .05, 1.), metal(210, .5, 7, 9, 71) * .5), 2.), .27)), .5, .2), .9)
    save("rune", verb(mix(fm(523, 2.0, 1.6, 1.1, 4.5) * .7, fm(1046, 3.01, .6, .8, 7) * .3, np.sin(TAU * 261.6 * T(1.)) * env(SR, .01, .7) * .4), 1.0, .35), .8)
    save("splash", mix(bp(nz(.55), 900, .6) * env(int(.55 * SR), .008, .28, 2.4), *[at(sweep(380 + R.random() * 500, 900 + R.random() * 700, .07, 1.2) * env(int(.07 * SR), .004, .045) * .5, .06 + R.random() * .38) for _ in range(12)], thud(120, 60, .2, .03, .6) * .6), .8)
    save("friend", verb(mix(*[at(pl(f, .9, 5.5) * .6, i * .10) for i, f in enumerate((659, 880, 1109, 1319))], at(form([320, 460, 420], [OO, AH, OO], .28, .07) * .25, .30)), .7, .3), .75)
    n = int(1.7 * SR); t = T(1.7); save("portal", verb(mix(bp(nz(1.7), 700, .8) * np.sin(np.pi * t / 1.7)**2 * .9, sweep(110, 520, 1.7, 1.6) * np.sin(np.pi * t / 1.7)**1.5 * .5, sweep(164, 780, 1.7, 1.6) * np.sin(np.pi * t / 1.7)**1.5 * .3, *[at(pl(f, .8, 6) * .3, .75 + i * .07) for i, f in enumerate((880, 1109, 1319, 1760))]), 1.3, .4), .85)
    save("event", verb(mix(metal(196, 2.2, 10, 2.2, 90) * .8, metal(294, 2., 8, 2.8, 91) * .5, thud(80, 40, .6, .03, .4)), 1.6, .4), .8)
    save("growl", mix(form([78, 112, 96, 66], [UH, AH, AH, OO], .85, .45, .03) * env(int(.85 * SR), .06, .7, 1.4), lp(nz(.85), 320) * env(int(.85 * SR), .08, .6, 1.6) * .35), .85)
    save("laugh", verb(mix(*[at(form([560 - 30 * k, 760 - 40 * k, 520 - 30 * k], [EE, AH, EE], .13, .10), k * .135) * (1 - .10 * k) for k in range(5)]), .25, .12), .75)
    g = np.zeros(int(4 * SR)); idx = np.arange(len(g)); X = np.fft.rfft(R.standard_normal(len(g))); w = np.fft.rfftfreq(len(g), 1 / SR); low = np.fft.irfft(X / np.sqrt(1 + (w / 260)**4) * (w > 30), len(g)); g += low / low.std() * .10 * (1 + .35 * np.sin(TAU * idx / len(g) * 5) + .25 * np.sin(TAU * idx / len(g) * 11))
    for _ in range(95): s = hp(nz(.016), 1100) * env(int(.016 * SR), .0008, .004) * (.12 + R.random()**3 * .9); i = (int(R.random() * len(g)) + np.arange(len(s))) % len(g); np.add.at(g, i, s)
    save("l_fire", g, .7, 0)
    t = np.arange(int(4 * SR)) / SR; h = sum(np.sin(TAU * f * t + p) * a * (1 + .4 * np.sin(TAU * t * q / 4)) for f, p, a, q in ((82.5, 0, .5, 1), (123.75, 1, .35, 2), (165, 2, .28, 3), (247.5, .5, .15, 5), (330.25, 1.5, .10, 7), (495, .2, .05, 9))); X = np.fft.rfft(R.standard_normal(len(t))); w = np.fft.rfftfreq(len(t), 1 / SR); a = np.fft.irfft(X * np.exp(-((w - 900) / 350)**2), len(t)); save("l_portal", h + a / a.std() * .07 * (1 + .6 * np.sin(TAU * t * 2 / 4)), .6, 0)
    print("sfx2", flush=True)
def music2():
    Dm, C, Bb, F_, Gm, A7, Am = [62, 65, 69], [60, 64, 67], [58, 62, 65], [53, 57, 60], [55, 58, 62], [57, 61, 64], [57, 60, 64]
    s = Song(84, 24, "m_camp"); prog = [Dm, C, Bb, F_, Gm, Dm, Bb, A7]
    mel = [[(0, 74, 1.5), (1.5, 76, .5), (2, 77, 1), (3, 76, 1)], [(0, 72, 2), (2, 67, 1), (3, 72, 1)], [(0, 74, 1.5), (1.5, 70, .5), (2, 74, 1), (3, 77, 1)], [(0, 81, 3)], [(0, 79, 1.5), (1.5, 77, .5), (2, 74, 1), (3, 70, 1)], [(0, 77, 1.5), (1.5, 76, .5), (2, 74, 2)], [(0, 70, 1), (1, 74, 1), (2, 77, 1), (3, 74, 1)], [(0, 76, 2), (2, 73, 2)]]
    for b in range(24):
        ch = prog[b % 8]; s.put(b * 4, ins("pad", tuple(c - 12 for c in ch), 4 * s.b, 760), .40, 0, .5); arp(s, b, "kalimba", ch, ("0.1.2.3.4.3.2.1.", "0.2.1.3.2.4.3.2.")[b % 2], .40, 12, .45); s.put(b * 4, ins("bass", ch[0] - 24, 3.2 * s.b), .46, 0, .1)
        if b >= 4: perc(s, b, {"djb": "x.....x...o.....", "djt": "....o.......o.o.", "shake": "..o...o...o...o."}, .42)
        if 4 <= b < 12: line(s, b, "flute", mel[b % 8 if b >= 8 else b % 8], .30, .15)
        if b >= 12: perc(s, b, {"taiko": "x.......o......."}, .5); line(s, b, "horn", [(q, m - 12, d) for q, m, d in mel[b % 8]], .30, -.15); b % 2 == 0 and s.put(b * 4, ins("choir", ch[0], 7 * s.b), .15, 0, .7)
        if b >= 20: line(s, b, "flute", [(0, ch[2] + 12, 1.8), (2, ch[1] + 12, 1.8)], .2, .3)
        b % 8 == 7 and arp(s, b, "bell", ch, "........1.2.3.4.", .16, 12, .5)
    s.done(2.8, 1.1, 5200)
    Bm, G, Em, Fs = [59, 62, 66], [55, 59, 62], [52, 55, 59], [54, 58, 61]; prog = [Bm, Bm, G, Fs, Bm, Em, G, Fs]
    s = Song(100, 16, "m_palace_a")
    for b in range(16):
        ch = prog[(b // 2) % 8]; b % 2 or s.put(b * 4, ins("pad", tuple(ch), 8 * s.b, 900), .42, 0, .65); arp(s, b, "bell", ch, ("0.....3.....2...", "....4.....1.....", "0...2.....5.....", "..3.....4.....2.")[b % 4], .24, 12, .75); b % 4 == 0 and s.put(b * 4, ins("choir", ch[0], 7 * s.b), .20, 0, .8); s.put(b * 4, ins("bass", ch[0] - 24, 3.3 * s.b), .46, 0, .1); perc(s, b, {"taiko": "x..............." if b % 2 == 0 else "............o...", "shake": "....o.......o..."}, .5)
    s.done(3.4, 1.25, 6500)
    s = Song(100, 16, "m_palace_b")
    for b in range(16):
        ch = prog[(b // 2) % 8]; perc(s, b, {"taiko": "X..x..X...x.X...", "snare": "....X..o....X.oo" if b % 4 == 3 else "....X.......X...", "djb": "x.x..x.x..x.x.x.", "hat": "x.xxx.xxx.xxx.xx", "anvil": "............x..." if b % 2 else "................"}, .70)
        for i, c in enumerate("0.00..0.0.00.1.2"): c != "." and s.put(b * 4 + i * .25, ins("growl", ch[int(c) % 3] - 24, .24), .46, 0, .06)
        arp(s, b, "marimba", ch, ("0.2.4.2.0.3.4.3.", "0.2.3.4.5.4.3.2.")[b % 2], .36, 12); b % 2 == 0 and s.put(b * 4, ins("choir", ch[0] + 12, 6 * s.b), .22, 0, .65)
        b >= 4 and line(s, b, "horn", [[(0, 66, 1.4), (1.5, 62, .5), (2, 59, 2)], [(0, 62, 1), (1, 64, 1), (2, 66, 2)], [(0, 67, 1.4), (1.5, 66, .5), (2, 62, 2)], [(0, 66, 1), (1, 64, 1), (2, 61, 2)]][b % 4], .36)
    s.done(1.9, .85, 5200, 1.9)
    def sting(name, seq, bars=2): s = Song(120, bars, name); [s.put(b, ins(i, m, dd) if i in ("horn", "choir", "flute") else ins(i, m) if i not in ("taiko", "snare", "djs") else ins(i), g, p, .4) for b, i, m, dd, g, p in seq]; s.done(1.4, .8)
    sting("levelup", [(i * .22, "bell", m, 0, .5, (-.3, .3)[i % 2]) for i, m in enumerate((62, 66, 69, 74))] + [(.9, "horn", 74, 1.0, .6, 0), (.9, "horn", 69, 1.0, .45, .3), (.9, "horn", 66, 1.0, .45, -.3), (.9, "taiko", 0, 0, .9, 0), (0, "djs", 0, 0, .5, 0)]); sting("rare", [(i * .14, "bell", m, 0, .5, (-.4, .4)[i % 2]) for i, m in enumerate((69, 73, 76, 81, 85, 88))] + [(.84, "choir", 81, 1.1, .35, 0), (.84, "choir", 76, 1.1, .3, .3), (.84, "bell", 93, 0, .4, 0)])
def ambient2():
    def loop(name, d, f): n = int(d * SR); x = np.zeros((n, 2)); f(x, n); save(name, x, .6, 0); print(name, flush=True)
    def circ(n, c, o=1, lo=0): X = np.fft.rfft(R.standard_normal(n)); w = np.fft.rfftfreq(n, 1 / SR); y = np.fft.irfft(X / np.sqrt(1 + (w / c)**(2 * o)) * (1 if not lo else 1 / np.sqrt(1 + (lo / np.maximum(w, 1))**2)), n); return y / y.std()
    def add(x, t, s, g, p): i = (int(t * SR) + np.arange(len(s))) % len(x); np.add.at(x[:, 0], i, s * g * (1 - p)); np.add.at(x[:, 1], i, s * g * p)
    def palace(x, n):
        t = np.arange(n) / n
        for k in (0, 1): sw = (.55 + .45 * np.sin(TAU * (t * 2 + .25 * k))) * (.8 + .2 * np.sin(TAU * t * 5)); x[:, k] += circ(n, 420, 2, 140) * .11 * sw + circ(n, 1500, 2, 700) * .035 * sw**2
        for _ in range(14): add(x, R.random() * n / SR, verb(fm(1800 + R.random() * 2600, 2.76, .4, .9, 5), 1.9, .8, 8000), .07, R.random())
    def hall(x, n):
        for k in (0, 1): x[:, k] += circ(n, 210, 1, 50) * .06
        for _ in range(4): add(x, R.random() * n / SR, verb(metal(300 + R.random() * 200, .5, 6, 9, int(R.random() * 99)), 1.8, .9, 2600), .03, R.random())
        for _ in range(3): add(x, R.random() * n / SR, verb(form([230, 330, 300], [OO, OO, OO], .16, .05), 2., .95, 1800), .035, R.random())
        for _ in range(5): add(x, R.random() * n / SR, verb(lp(saw(np.cumsum(np.interp(T(.5), [0, .5], [70, 96])) / SR), 700) * env(int(.5 * SR), .1, .3), 1.6, .9, 1500), .02, R.random())
    loop("a_palace", 18, palace); loop("a_camp", 18, hall)
sfx2(); ambient2(); music2(); print("done", flush=True)
