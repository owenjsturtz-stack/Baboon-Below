"""Tileable stylised surfaces: name_a.png (colour, height in alpha) and name_n.png (rg normal, b glow, a gloss). Plus fx, icon and sky textures."""
import numpy as np, sys, os, zlib, struct, math
OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True); N = 1024; F = np.float32
def write_png(path, a):
    h, w, c = a.shape; raw = np.concatenate([np.zeros((h, 1), np.uint8), a.reshape(h, -1)], 1).tobytes()
    def ch(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    open(path, "wb").write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, {3: 2, 4: 6}[c], 0, 0, 0)) + ch(b"IDAT", zlib.compress(raw, 6)) + ch(b"IEND", b""))
def rng(s): return np.random.default_rng(s)
def pn(freq, seed, oct=4, n=N, sx=1, sy=1):
    """periodic smooth noise, 0..1"""
    r = np.zeros((n, n), F); a = 1; tot = 0; y, x = np.mgrid[0:n, 0:n].astype(F) / n
    for o in range(oct):
        fx, fy = max(1, int(round(freq * sx * 2**o))), max(1, int(round(freq * sy * 2**o))); g = rng(seed + o * 17).random((fy, fx)).astype(F)
        u, v = x * fx, y * fy; i, j = np.floor(u).astype(int), np.floor(v).astype(int); f, h = u - i, v - j; f = f * f * f * (f * (f * 6 - 15) + 10); h = h * h * h * (h * (h * 6 - 15) + 10)
        a00, a10, a01, a11 = g[j % fy, i % fx], g[j % fy, (i + 1) % fx], g[(j + 1) % fy, i % fx], g[(j + 1) % fy, (i + 1) % fx]
        r += a * ((a00 * (1 - f) + a10 * f) * (1 - h) + (a01 * (1 - f) + a11 * f) * h); tot += a; a *= .5
    return r / tot
def vor(freq, seed, jit=.9, warp=0., n=N):
    """periodic cells: nearest distance, edge distance, cell id"""
    y, x = np.mgrid[0:n, 0:n].astype(F) / n
    if warp: x = x + (pn(freq * .7, seed + 91, 3, n) - .5) * warp / freq; y = y + (pn(freq * .7, seed + 92, 3, n) - .5) * warp / freq
    R = rng(seed); px, py = R.random((freq, freq)).astype(F), R.random((freq, freq)).astype(F); u, v = x * freq, y * freq; i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    d1 = np.full((n, n), 9, F); d2 = d1.copy(); cid = np.zeros((n, n), int); bx = np.zeros((n, n), F); by = bx.copy(); P = []
    for dy in range(-2, 3):
        for dx in range(-2, 3):
            a, b = (i + dx) % freq, (j + dy) % freq; X, Y = i + dx + .5 + (px[b, a] - .5) * jit - u, j + dy + .5 + (py[b, a] - .5) * jit - v; P.append((X, Y, b * freq + a)); d = X * X + Y * Y
            m = d < d1; d1 = np.where(m, d, d1); bx = np.where(m, X, bx); by = np.where(m, Y, by); cid = np.where(m, b * freq + a, cid)
    e = np.full((n, n), 9, F)
    for X, Y, c in P:
        ex, ey = X - bx, Y - by; L = np.sqrt(ex * ex + ey * ey); m = L > 1e-3; e = np.where(m, np.minimum(e, ((bx + X) * .5 * ex + (by + Y) * .5 * ey) / np.maximum(L, 1e-3)), e)
    return np.sqrt(d1), e, cid
def blur(a, r):
    k = np.fft.rfftfreq(a.shape[1]) * a.shape[1]; q = np.fft.fftfreq(a.shape[0]) * a.shape[0]; g = np.exp(-2 * (math.pi * r / a.shape[0])**2 * (k[None]**2 + q[:, None]**2)); return np.fft.irfft2(np.fft.rfft2(a) * g, a.shape).astype(F)
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def C(*c): return np.array(c, F)[None, None]
def save(name, col, h, glow=None, gloss=None, bump=6., n=N):
    h = (h - h.min()) / max(1e-6, h.max() - h.min()); dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * bump * n / 1024 * 3.2; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * bump * n / 1024 * 3.2
    L = np.sqrt(dx * dx + dy * dy + 1); nx, ny = -dx / L, dy / L; ao = np.clip(1 - (blur(h, 14) - h) * 2.4, .35, 1.12); edge = np.clip((h - blur(h, 3)) * 7, -.35, .5)
    c = np.clip(col * ao[..., None] * (1 + edge[..., None]), 0, 1); glow = np.zeros_like(h) if glow is None else glow; gloss = np.full_like(h, .15) if gloss is None else gloss; c = c * (1 - glow[..., None] * .0)
    q = lambda a: (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8); write_png(f"{OUT}/{name}_a.png", np.dstack([q(c), q(h)])); write_png(f"{OUT}/{name}_n.png", np.dstack([q(nx * .5 + .5), q(ny * .5 + .5), q(glow), q(gloss)])); print(name, flush=True)
def bricks(rows, seed, per=(2, 4), gap=.010, rd=.016, wob=.012):
    """rows of uneven rounded blocks. returns height mask 0..1, per-block random, edge distance"""
    y, x = np.mgrid[0:N, 0:N].astype(F) / N; x = x + (pn(5, seed + 5, 3) - .5) * wob; y = y + (pn(5, seed + 6, 3) - .5) * wob; R = rng(seed); hs = R.random(rows) * .5 + .8; ys = np.concatenate([[0], np.cumsum(hs / hs.sum())]); y = y % 1; d = np.full((N, N), -1, F); rid = np.zeros((N, N), F)
    for r in range(rows):
        k = R.integers(per[0], per[1] + 1); w = R.random(k) * .7 + .65; xs = np.concatenate([[0], np.cumsum(w / w.sum())]); off = R.random()
        for c in range(k):
            cx, hw, cy, hh = (xs[c] + xs[c + 1]) / 2 + off, (xs[c + 1] - xs[c]) / 2 - gap, (ys[r] + ys[r + 1]) / 2, (ys[r + 1] - ys[r]) / 2 - gap
            qx, qy = np.abs((x - cx + .5) % 1 - .5) - hw + rd, np.abs(y - cy) - hh + rd; e = -(np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - rd); m = e > d; d = np.where(m, e, d); rid = np.where(m & (e > -gap * 1.2), R.random(), rid)
    return ss(-.002, .020, d), rid, d
def tint(base, rid, var, cols=None):
    c = base * (1 + (rid[..., None] - .5) * var)
    if cols is not None: k = (rid * 997 % 1 * len(cols)).astype(int); c = c * np.array(cols, F)[k]
    return c
def cracks(seed, freq=5, w=.03): d, e, c = vor(freq, seed, .95, .55); m = pn(4, seed + 3, 2); return ss(w, 0, e) * ss(.50, .62, m)

def crypt():
    b, rid, d = bricks(6, 11, (2, 4)); rough = pn(9, 3, 5); fine = pn(48, 9, 3); cr = cracks(21, 5, .035) * b; chip = ss(.60, .72, pn(14, 31, 3)) * ss(.03, .004, d); h = b * (.62 + rid * .16) + rough * .20 * b + fine * .05 - cr * .28 - chip * .22 * b + (1 - b) * pn(30, 5, 3) * .12
    c = tint(C(.50, .48, .43), rid, .34, [(1, 1, 1), (1.06, .98, .90), (.92, .97, .98), (.98, 1.03, .94)]) * (.78 + .44 * rough[..., None]) * (.9 + .2 * fine[..., None]); m = (1 - b)[..., None]; c = c * (1 - m) + C(.21, .20, .17) * m
    st = ss(.56, .74, pn(3, 41, 5, sy=.6))[..., None] * .5; c = c * (1 - st) + c * C(.62, .78, .50) * st; save("crypt_wall", c, h, gloss=.10 + .12 * b)
    dd, e, cid = vor(5, 14, .62, .35); R = rng(5).random(64).astype(F); rid = R[cid % 64]; b = ss(.020, .11, e); rough = pn(10, 6, 5); fine = pn(52, 19, 3); cr = cracks(33, 6, .03) * b; h = b * (.66 + rid * .14) + rough * .17 * b + fine * .05 - cr * .24 + (1 - b) * pn(34, 8, 3) * .16
    c = tint(C(.47, .44, .39), rid, .32, [(1, 1, 1), (1.05, .98, .91), (.93, .98, 1.0)]) * (.76 + .46 * rough[..., None]) * (.9 + .2 * fine[..., None]); m = (1 - b)[..., None]; c = c * (1 - m) + C(.17, .17, .11) * (.7 + .6 * pn(40, 2, 3))[..., None] * m; save("crypt_floor", c, h, gloss=.16 + .20 * b * rough)
    g = pn(14, 71, 5); f = pn(70, 72, 3); cl = vor(16, 73, .95, .4)[0]; h = (1 - np.clip(cl, 0, 1)) * .55 + g * .4 + f * .25; save("moss", (C(.24, .36, .11) + C(.22, .22, .06) * h[..., None]) * (.55 + .8 * f[..., None]), h, gloss=np.full((N, N), .05, F), bump=5)
def forge():
    b, rid, d = bricks(5, 51, (2, 3), .012, .012, .006); rough = pn(8, 53, 5); fine = pn(56, 59, 3); dd, e, cid = vor(4, 57, .95, .7); vein = ss(.040, .006, e) * ss(.47, .60, pn(3, 58, 3)); hot = np.clip(vein * 1.2, 0, 1) * (.65 + .35 * b); h = b * (.66 + rid * .16) + rough * .16 * b + fine * .05 - vein * .40
    c = tint(C(.27, .235, .23), rid, .38, [(1, 1, 1), (1.12, .97, .90), (.95, .96, 1.06)]) * (.74 + .52 * rough[..., None]) * (.88 + .24 * fine[..., None]); m = (1 - b)[..., None]; c = c * (1 - m) + C(.10, .08, .075) * m; g = hot[..., None]; c = c * (1 - g) + (C(1., .33, .05) * (1 - g) + C(1., .72, .22) * g) * g; save("forge_wall", c, h, hot, .22 + .3 * b)
    b, rid, d = bricks(3, 61, (2, 2), .012, .02, .004); rough = pn(7, 63, 5); fine = pn(50, 69, 3); y, x = np.mgrid[0:N, 0:N].astype(F) / N; dd, e, cid = vor(5, 67, .95, .7); vein = ss(.030, .004, e) * ss(.53, .63, pn(3, 68, 3)); scr = ss(.70, .80, pn(4, 62, 4, sx=.4, sy=9)) * .10; h = b * (.7 + rid * .1) + rough * .14 * b + fine * .04 - vein * .3 - scr
    c = tint(C(.255, .235, .235), rid, .28, [(1, 1, 1), (1.08, .98, .93)]) * (.74 + .5 * rough[..., None]) * (.9 + .2 * fine[..., None]); m = (1 - b)[..., None]; iron = C(.33, .29, .26) * (.7 + .6 * pn(24, 65, 3))[..., None]; c = c * (1 - m) + iron * m; h = h + (1 - b) * .78; g = vein[..., None]; c = c * (1 - g) + (C(1., .33, .05) * (1 - g) + C(1., .72, .22) * g) * g; save("forge_floor", c, h, vein, .25 + .45 * (1 - b) + .2 * b * rough)
    g = pn(12, 81, 5); f = pn(64, 82, 4); cl = vor(9, 83, .95, .6)[1]; h = ss(0, .3, cl) * .5 + g * .5 + f * .2; em = ss(.05, .0, cl) * ss(.55, .7, pn(5, 84, 3)) * .8; save("ash", (C(.17, .15, .15) + C(.12, .10, .10) * g[..., None]) * (.6 + .8 * f[..., None]) * (1 - em[..., None]) + C(1., .4, .08) * em[..., None], h, em, np.full((N, N), .06, F))
    d1, e1, c1 = vor(5, 91, .95, .9); d2, e2, c2 = vor(11, 92, .95, .6); cr = ss(.02, .16, e1) * (.55 + .45 * ss(.0, .10, e2)); n = pn(8, 93, 5); h = cr * .7 + n * .3; k = cr[..., None]; c = (C(1., .50, .08) + C(0, .32, .12) * ss(.05, .0, e1)[..., None]) * (1 - k) + C(.24, .07, .04) * (.6 + .8 * n[..., None]) * k; save("lava", c, h, np.clip(1 - cr * .86, 0, 1), .3 + .3 * (1 - cr))
def crystal():
    d, e, cid = vor(5, 101, .98, .15); R = rng(7).random((64, 2)).astype(F) - .5; d2, e2, c2 = vor(11, 103, .98, .2); R2 = rng(8).random((256, 2)).astype(F) - .5; y, x = np.mgrid[0:N, 0:N].astype(F) / N
    rough = pn(9, 105, 5); fine = pn(50, 109, 3); fac = (R[cid % 64, 0] + 0) * .5 + (R2[c2 % 256, 0]) * .28; ridge = ss(.0, .09, e) * .5 + ss(.0, .06, e2) * .22; h = ridge + fac * .55 + rough * .16 + fine * .05; vn = vor(3, 107, .95, .9)[1]; vein = ss(.050, .010, vn) * ss(.46, .58, pn(3, 108, 3)); rid = (fac - fac.min()) / (fac.max() - fac.min())
    c = tint(C(.29, .27, .42), rid, .55, [(1, 1, 1), (.88, 1.0, 1.10), (1.10, .92, 1.08)]) * (.76 + .48 * rough[..., None]) * (.9 + .2 * fine[..., None]); g = vein[..., None]; c = c * (1 - g) + (C(.30, .85, 1.) * (1 - g) + C(.75, .98, 1.) * g) * g; save("crystal_wall", c, h + vein * .15, vein * .85, .30 + .35 * ss(.05, .15, e) + .3 * vein)
    d, e, cid = vor(6, 121, .85, .3); R = rng(9).random(64).astype(F); rid = R[cid % 64]; b = ss(.015, .15, e); rough = pn(9, 125, 5); fine = pn(54, 129, 3); peb = ss(.38, .10, vor(26, 127, .9)[0]) * ss(.52, .62, pn(5, 128, 3)); h = b * (.55 + rid * .16) + rough * .2 + fine * .05 + peb * .16; sp = ss(.12, .03, vor(20, 131, .95)[0]) * ss(.60, .68, pn(6, 132, 3))
    c = tint(C(.31, .29, .40), rid, .34, [(1, 1, 1), (.92, 1., 1.08), (1.08, .95, 1.05)]) * (.74 + .5 * rough[..., None]) * (.9 + .2 * fine[..., None]); m = (1 - b)[..., None]; c = c * (1 - m) + C(.13, .12, .19) * m; g = sp[..., None]; c = c * (1 - g) + C(.70, .92, 1.) * g; save("crystal_floor", c, h, sp * .8, .32 + .35 * b * rough)
    n = pn(6, 141, 5); f = pn(60, 142, 3); d, e, _ = vor(7, 143, .95, .8); ck = ss(.03, .0, e) * ss(.5, .62, pn(4, 144, 3)); h = n * .7 + f * .1 + ck * .2; save("ice", (C(.55, .74, .88) + C(.28, .20, .12) * n[..., None]) * (.9 + .2 * f[..., None]) + C(.2, .2, .2) * ck[..., None], h, ck * .15, .75 + .2 * n, bump=3)
def camp():
    n = pn(7, 151, 5); f = pn(60, 152, 4); d, e, cid = vor(24, 153, .95, .4); st = ss(.36, .12, vor(15, 155, .9)[0]) * ss(.60, .70, pn(6, 156, 3)); h = n * .5 + f * .2 + st * .45; c = C(.40, .28, .17) * (.65 + .7 * n[..., None]) * (.8 + .4 * f[..., None]); g = st[..., None]; c = c * (1 - g) + C(.52, .49, .44) * (.7 + .5 * f[..., None]) * g; save("dirt", c, h, gloss=np.full((N, N), .08, F))
    bl = np.zeros((N, N), F); 
    for i, (fx, fy) in enumerate(((60, 9), (72, 11), (54, 8))): s = pn(1, 160 + i, 1, sx=fx, sy=fy); bl = np.maximum(bl, np.roll(s, i * 97, 1) * (.7 + .3 * pn(12, 165 + i, 3)))
    n = pn(5, 169, 4); h = bl * .8 + n * .3; save("grass", (C(.20, .33, .08) + C(.22, .22, .05) * bl[..., None]) * (.55 + .8 * n[..., None]), h, gloss=np.full((N, N), .10, F), bump=5)
    y, x = np.mgrid[0:N, 0:N].astype(F) / N; k = 6; p = np.floor(x * k); fx = x * k - p; R = rng(4).random(k).astype(F); rid = R[p.astype(int) % k]; b = ss(0, .05, np.minimum(fx, 1 - fx)); gr = pn(1, 171, 4, sx=64, sy=3); wv = np.sin((x * 40 + pn(3, 172, 3) * 5) * 6.283) * .5 + .5; h = b * (.7 + rid * .12) + gr * .16 * b + wv * .05; save("wood", tint(C(.46, .30, .17), rid, .4) * (.62 + .62 * gr[..., None]) * (.35 + .65 * b[..., None]), h, gloss=.15 + .12 * gr)

def icons():
    """4x4 sheet of 128px white-on-clear symbols"""
    S = 128; n = 4; sheet = np.zeros((S * n, S * n), F); y, x = np.mgrid[0:S, 0:S].astype(F); x = (x + .5) / S * 2 - 1; y = 1 - (y + .5) / S * 2; aa = 2.2 / S
    circ = lambda cx, cy, r: np.hypot(x - cx, y - cy) - r
    def seg(ax, ay, bx, by, r): px, py, qx, qy = x - ax, y - ay, bx - ax, by - ay; t = np.clip((px * qx + py * qy) / (qx * qx + qy * qy), 0, 1); return np.hypot(px - t * qx, py - t * qy) - r
    def bx(cx, cy, hx, hy, r=.05): qx, qy = np.abs(x - cx) - hx + r, np.abs(y - cy) - hy + r; return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r
    def poly(p):
        d = np.full((S, S), 9, F); s = np.ones((S, S), F)
        for (ax, ay), (cx, cy) in zip(p, p[1:] + p[:1]): d = np.minimum(d, seg(ax, ay, cx, cy, 0)); c1 = (ay <= y) & (cy > y); c2 = (cy <= y) & (ay > y); cr = (cx - ax) * (y - ay) - (x - ax) * (cy - ay); s = np.where((c1 & (cr > 0)) | (c2 & (cr < 0)), -s, s)
        return d * s
    U = lambda *a: np.minimum.reduce(a); cut = lambda a, b: np.maximum(a, -b); I = []
    I.append(U(cut(U(circ(0, .12, .52), bx(0, -.42, .30, .24)), U(circ(-.21, .08, .15), circ(.21, .08, .15), poly([(-.07, -.16), (.07, -.16), (0, -.02)]), bx(-.1, -.58, .025, .12), bx(.1, -.58, .025, .12)))))      # 0 skull = fight
    I.append(U(seg(-.55, -.55, .42, .42, .085), seg(.55, -.55, -.42, .42, .085), poly([(.32, .52), (.68, .68), (.52, .32)]), poly([(-.32, .52), (-.68, .68), (-.52, .32)]), seg(-.62, -.28, -.28, -.62, .07), seg(.62, -.28, .28, -.62, .07)))  # 1 crossed swords = elite
    I.append(cut(U(bx(0, -.22, .62, .34), cut(circ(0, .08, .62), bx(0, -.5, 1, .55, 0))), U(bx(0, .06, .7, .035, 0), circ(0, -.08, .09))))      # 2 chest
    a = np.arctan2(y, x); I.append(cut(cut(circ(0, .20, .70), circ(0, .52, .74)), bx(0, .75, 1, .22, 0)) if False else np.maximum(circ(-.05, .30, .82), -circ(-.05, .62, .82)))      # 3 banana
    I.append(U(circ(-.27, .22, .33), circ(.27, .22, .33), poly([(-.56, .08), (.56, .08), (0, -.66)])))      # 4 heart
    st = [(math.sin(i * math.pi / 5) * (.72 if i % 2 == 0 else .32), math.cos(i * math.pi / 5) * (.72 if i % 2 == 0 else .32)) for i in range(10)]; I.append(poly(st))      # 5 star = power
    I.append(U(poly([(-.62, .02), (-.50, .52), (-.18, .18), (0, .64), (.18, .18), (.50, .52), (.62, .02), (.52, -.42), (-.52, -.42)]), bx(0, -.55, .53, .09)))      # 6 crown = boss
    I.append(U(cut(circ(0, -.08, .50), circ(0, -.08, .36)), seg(0, .26, 0, .60, .09), cut(circ(0, .5, .22), circ(0, .5, .10))) if False else U(cut(bx(0, -.18, .50, .42, .12), U(circ(0, -.10, .10), bx(0, -.28, .045, .14))), cut(cut(circ(0, .22, .36), circ(0, .22, .22)), bx(0, -.1, 1, .30, 0))))      # 7 lock
    I.append(U(poly([(-.08, .72), (.30, .72), (.08, .16), (.42, .16), (-.22, -.74), (-.04, -.10), (-.40, -.10)])))      # 8 bolt
    fl = np.minimum(circ(0, -.24, .42), poly([(-.40, -.12), (-.30, .28), (-.12, .10), (.02, .74), (.22, .26), (.32, .34), (.41, -.12)])); I.append(cut(fl, np.minimum(circ(0, -.34, .19), poly([(-.18, -.30), (.02, .08), (.18, -.30)]))))      # 9 flame
    sn = [seg(-math.cos(t) * .66, -math.sin(t) * .66, math.cos(t) * .66, math.sin(t) * .66, .055) for t in (math.pi / 2, math.pi / 6, -math.pi / 6)]; sn += [seg(math.cos(t) * .40, math.sin(t) * .40, math.cos(t + s * .42) * .62, math.sin(t + s * .42) * .62, .045) for t in [math.pi / 6 + i * math.pi / 3 for i in range(6)] for s in (-1, 1)]; I.append(U(*sn))      # 10 snowflake
    I.append(U(bx(.04, -.06, .40, .36, .16), *[bx(-.27 + i * .205, .28, .092, .20, .085) for i in range(4)], bx(-.44, -.10, .12, .24, .10)))      # 11 fist
    I.append(U(*[circ(math.cos(t) * .30, math.sin(t) * .30 + .10, .27) for t in (math.pi / 4, 3 * math.pi / 4, 5 * math.pi / 4, 7 * math.pi / 4)], seg(.02, -.1, .16, -.70, .06)))      # 12 clover
    I.append(cut(U(bx(0, -.10, .60, .46, .08), poly([(-.72, .34), (-.52, .66), (.52, .66), (.72, .34)])), U(bx(0, -.30, .16, .30, .02), bx(-.38, -.12, .13, .13, .02), bx(.38, -.12, .13, .13, .02))))      # 13 shop
    I.append(U(poly([(-.12, .62), (.12, .62), (.12, -.10), (.46, -.10), (0, -.68), (-.46, -.10), (-.12, -.10)])))      # 14 stairs down
    I.append(U(cut(cut(circ(0, .22, .38), circ(0, .22, .20)), poly([(-.6, .12), (-.02, .12), (-.02, -.4), (-.6, -.4)])), seg(.0, -.02, 0, -.20, .09), circ(0, -.52, .115)))      # 15 question
    for i, d in enumerate(I): sheet[(i // n) * S:(i // n) * S + S, (i % n) * S:(i % n) * S + S] = np.clip(.5 - d / aa, 0, 1)
    q = (sheet * 255).astype(np.uint8); write_png(f"{OUT}/icons.png", np.dstack([np.full_like(q, 255)] * 3 + [q])); print("icons")
def fx():
    n = 256; y, x = np.mgrid[0:n, 0:n].astype(F); x = (x + .5) / n * 2 - 1; y = 1 - (y + .5) / n * 2; r = np.hypot(x, y); q = lambda a: (np.clip(a, 0, 1) * 255).astype(np.uint8); z = np.zeros((n, n), F)
    def put(name, a, rgb=None): write_png(f"{OUT}/{name}.png", np.dstack(([q(c) for c in rgb] if rgb else [q(z + 1)] * 3) + [q(a)]))
    put("fx_glow", np.clip(1 - r, 0, 1)**2.2); put("fx_spark", np.clip(1 - np.abs(x) * 7 / (1.02 - np.abs(y)).clip(.02), 0, 1) * np.clip(1 - np.abs(y), 0, 1)**.5)
    pf = pn(4, 201, 5, n); a = np.clip((1 - r * 1.05) * 1.6 + (pf - .5) * 1.5, 0, 1) * np.clip((1 - r) * 5, 0, 1); put("fx_smoke", a, [.72 + .5 * (pf - .3) + y * .12] * 3); put("fx_blob", np.clip(1 - r, 0, 1)**1.4 * .85)
    ang = np.arctan2(y, x); st = np.clip(1 - r / (.22 + .78 * np.abs(np.cos(ang * 2))**7), 0, 1); put("fx_star", np.clip(st * 1.8, 0, 1)); put("fx_ring", np.clip(1 - np.abs(r - .82) * 9, 0, 1)**1.3 + np.clip(1 - np.abs(r - .82) * 3, 0, 1)**2 * .35 * (r < .98))
    rune = np.clip(1 - np.abs(r - .90) * 22, 0, 1) + np.clip(1 - np.abs(r - .66) * 30, 0, 1); k = 10; af = (ang / (2 * math.pi) * k) % 1; rr = (r - .70) / .16; g = rng(3).random((5, 4, k)) > .45; ii, jj = np.clip((af * 6 - .5).astype(int), 0, 4), np.clip((rr * 4).astype(int), 0, 3); kk = (np.floor(ang / (2 * math.pi) * k).astype(int)) % k; rune += np.where((rr > 0) & (rr < 1) & (af * 6 > .5) & (af * 6 < 5.5), g[ii, jj, kk], 0) * .9; tr = np.minimum(np.abs(np.cos(ang * 1.5)) * r - 0, 9); rune += np.clip(1 - np.abs(r * np.cos(((ang + math.pi / 2) % (2 * math.pi / 3)) - math.pi / 3) - .32) * 34, 0, 1) * (r < .66); put("fx_rune", rune)
    fl = pn(1, 211, 4, n, sx=5, sy=4); fl2 = pn(1, 217, 4, n, sx=9, sy=6); write_png(f"{OUT}/fx_noise.png", np.dstack([q(fl), q(fl2), q(pn(3, 221, 4, n)), q(pn(6, 223, 4, n))])); print("fx")
crypt(); forge(); crystal(); camp(); icons(); fx()
