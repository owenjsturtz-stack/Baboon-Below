"""Cartoon grass seen from above: thousands of short blades pointing every way, with clover and tiny flowers. Tiles in both directions."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import numpy as np
_m = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "tex.py"), encoding="utf8").read(); import types; T = types.ModuleType("tex"); exec(compile(_m.split("def crypt():")[0], "tex.py", "exec"), T.__dict__)
N, F = T.N, np.float32; T.OUT = sys.argv[1] if len(sys.argv) > 1 else T.OUT
R = np.random.default_rng(77); H = np.full((N, N), .34, F); COL = np.zeros((N, N, 3), F); COL[:] = (.17, .29, .055); big = T.pn(3, 31, 3); mid = T.pn(7, 32, 3)
def stamp(cx, cy, r, fn):
    r = int(r); xs = np.arange(int(cx) - r, int(cx) + r + 1); ys = np.arange(int(cy) - r, int(cy) + r + 1); X, Y = np.meshgrid(xs - cx, ys - cy); h, c, m = fn(X.astype(F), Y.astype(F)); ix = np.ix_(ys % N, xs % N); a = (m > .02) & (h > H[ix]); hh = H[ix]; cc = COL[ix]; k = np.clip(m, 0, 1)[..., None]; hh = np.where(a, h, hh); cc = np.where(a[..., None], cc * (1 - k) + c * k, cc); H[ix] = hh; COL[ix] = cc
greens = np.array([(.20, .36, .07), (.27, .43, .08), (.16, .31, .07), (.33, .47, .10), (.24, .38, .06)], F)
n = 6400
for i in range(n):
    lv = i / n; L = R.uniform(34, 74); W = R.uniform(4.2, 8.0); a = R.uniform(0, 6.283); bend = R.uniform(-.55, .55); cx, cy = R.uniform(0, N, 2); g = greens[R.integers(5)] * R.uniform(.80, 1.18); g = g * (.92 + .34 * lv) * (.72 + .56 * big[int(cy), int(cx)]); g = g * np.array((1 + .35 * (mid[int(cy), int(cx)] - .5), 1, 1), F)
    def blade(X, Y, a=a, L=L, W=W, bend=bend, g=g, lv=lv):
        u = (X * np.cos(a) + Y * np.sin(a)) / L + .5; v = -X * np.sin(a) + Y * np.cos(a) - bend * L * (u - .5) ** 2; w = W * np.clip(1 - u, 0, 1) ** .75 * np.clip(u * 9, 0, 1) + .01; q = np.abs(v) / w; m = np.clip((1 - q) * w * .9, 0, 1) * ((u > 0) & (u < 1)); ridge = 1 - q * q; h = lv * .45 + .45 + .16 * np.clip(u, 0, 1) + .05 * ridge; c = g[None, None] * (.78 + .48 * np.clip(u, 0, 1) + .22 * ridge - .25 * (q < .16))[..., None]; return h.astype(F), c.astype(F), m.astype(F)
    stamp(cx, cy, L * .62 + 3, blade)
# clover and little flowers
for i in range(46):
    cx, cy = R.uniform(0, N, 2); s = R.uniform(9, 14); a0 = R.uniform(0, 6.283); g = np.array((.13, .34, .09), F) * R.uniform(.9, 1.3)
    for k in range(3):
        a = a0 + k * 2.094; px, py = cx + np.cos(a) * s * .85, cy + np.sin(a) * s * .85
        def leaf(X, Y, s=s, g=g): d = np.hypot(X, Y) / s; m = np.clip((1 - d) * s * .7, 0, 1); return (1.02 + .06 * (1 - d * d)).astype(F), (g[None, None] * (1.25 - .45 * d + .3 * ((d > .45) & (d < .62)))[..., None]).astype(F), m.astype(F)
        stamp(px, py, s + 2, leaf)
for i in range(20):
    cx, cy = R.uniform(0, N, 2); s = R.uniform(6, 8.5); a0 = R.uniform(0, 6.283); pc = np.array([(.86, .84, .74), (.92, .72, .20), (.70, .52, .86)][R.integers(3)], F)
    for k in range(6):
        px, py = (cx + np.cos(a0 + k * 1.047) * s * 1.05, cy + np.sin(a0 + k * 1.047) * s * 1.05) if k < 5 or True else (cx, cy)
        def pet(X, Y, s=s, pc=pc): d = np.hypot(X, Y) / (s * .72); m = np.clip((1 - d) * s * .7, 0, 1); return (1.14 + .05 * (1 - d * d)).astype(F), (pc[None, None] * (1.05 - .3 * d)[..., None]).astype(F), m.astype(F)
        stamp(px, py, s + 2, pet)
    def eye(X, Y, s=s): d = np.hypot(X, Y) / (s * .62); m = np.clip((1 - d) * s * .7, 0, 1); return (1.24 + .05 * (1 - d * d)).astype(F), (np.array((.85, .55, .08), F)[None, None] * (1.1 - .3 * d)[..., None]).astype(F), m.astype(F)
    stamp(cx, cy, s + 2, eye)
Hb = H / H.max(); Hb = .55 * Hb + .45 * np.maximum(Hb, .42); COL *= .94
T.save("grass", np.clip(COL, 0, 1), T.blur(Hb, 1.0), gloss=np.full((N, N), .10, F) + .10 * Hb, bump=6)
print("grass ok", Hb.mean(), COL.mean((0, 1)))
