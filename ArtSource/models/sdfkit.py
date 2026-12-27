"""Sculpt-by-formula toolkit for Blender: smooth-blended shapes -> dense mesh -> low poly + baked textures + skin weights.
Front is -Y, up is +Z, metres. +X is the character's left."""
import bpy, bmesh, numpy as np, os, sys, math, time, zlib, struct
from mathutils import Vector, Matrix, Euler
F = np.float32

def srgb2lin(c):
    c = np.asarray(c, dtype=np.float64)
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)

def write_png(path, a):
    """a: HxWx3or4 uint8, row 0 = top"""
    h, w, c = a.shape
    raw = np.concatenate([np.zeros((h, 1), np.uint8), a.reshape(h, -1)], 1).tobytes()
    def ch(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + ch(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, {3: 2, 4: 6}[c], 0, 0, 0)) + ch(b"IDAT", zlib.compress(raw, 6)) + ch(b"IEND", b""))

# ---------- noise
def _hash(ix, iy, iz, s):
    h = (ix.astype(np.uint32) * np.uint32(374761393)) ^ (iy.astype(np.uint32) * np.uint32(668265263)) ^ (iz.astype(np.uint32) * np.uint32(2147483647)) ^ np.uint32(s * 1013904223 & 0xffffffff)
    h = (h ^ (h >> np.uint32(13))) * np.uint32(1274126177)
    return ((h ^ (h >> np.uint32(16))) & np.uint32(0xffff)).astype(F) / F(65535)
def noise(P, scale=1., seed=0):
    """value noise, 0..1"""
    with np.errstate(over="ignore"):
        q = P * F(scale); i = np.floor(q); f = (q - i).astype(F); f = f * f * (3 - 2 * f); i = i.astype(np.int64)
        r = np.zeros(len(P), F)
        for dx in (0, 1):
            wx = f[:, 0] if dx else 1 - f[:, 0]
            for dy in (0, 1):
                wy = f[:, 1] if dy else 1 - f[:, 1]
                for dz in (0, 1):
                    wz = f[:, 2] if dz else 1 - f[:, 2]
                    r += wx * wy * wz * _hash(i[:, 0] + dx, i[:, 1] + dy, i[:, 2] + dz, seed)
    return r
def fbm(P, scale=1., oct=3, seed=0):
    r = 0; a = .5; t = 0
    for o in range(oct): r = r + a * noise(P, scale * 2**o, seed + o); t += a; a *= .5
    return r / t
def cells(P, scale=1., seed=0):
    """distance to nearest and 2nd nearest random point"""
    with np.errstate(over="ignore"):
        q = P * F(scale); i = np.floor(q).astype(np.int64); f = (q - i).astype(F)
        d1 = np.full(len(P), 9, F); d2 = d1.copy()
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                for dz in (-1, 0, 1):
                    a, b, c = i[:, 0] + dx, i[:, 1] + dy, i[:, 2] + dz
                    vx = dx + _hash(a, b, c, seed) - f[:, 0]; vy = dy + _hash(a, b, c, seed + 7) - f[:, 1]; vz = dz + _hash(a, b, c, seed + 13) - f[:, 2]
                    d = np.sqrt(vx * vx + vy * vy + vz * vz)
                    d2 = np.where(d < d1, d1, np.minimum(d2, d)); d1 = np.minimum(d1, d)
    return d1, d2

# ---------- primitives (each returns distance for Nx3 points)
def _m(M): return [1, 0, 0, 0, 1, 0, 0, 0, 1] if M is None else [float(v) for v in np.asarray(M).ravel()]
def _rot(r): return np.array(Euler([math.radians(a) for a in r]).to_matrix(), F) if r is not None else None
def ell(c, r, rot=None):
    c = np.array(c, F); r = np.array(r if hasattr(r, "__len__") else (r, r, r), F); M = _rot(rot)
    def f(P):
        q = P - c
        if M is not None: q = q @ M
        k0 = np.linalg.norm(q / r, axis=1); k1 = np.linalg.norm(q / (r * r), axis=1)
        return k0 * (k0 - 1) / np.maximum(k1, 1e-6)
    f.bs = (c, float(r.max())); f.pr = (0, [*c, *r, *_m(M)]); return f
def cap(a, ra, b, rb):
    a = np.array(a, F); b = np.array(b, F); ab = b - a; L = max(float(ab @ ab), 1e-9)
    def f(P):
        q = P - a; t = np.clip((q @ ab) / L, 0, 1)
        return np.linalg.norm(q - t[:, None] * ab, axis=1) - (ra + t * (rb - ra))
    f.bs = ((a + b) / 2, math.sqrt(L) / 2 + max(ra, rb)); f.pr = (1, [*a, ra, *b, rb]); return f
def box(c, h, rd=.01, rot=None, taper=0):
    """rounded box, taper narrows x,y towards +z"""
    c = np.array(c, F); h = np.array(h, F); M = _rot(rot)
    def f(P):
        q = P - c
        if M is not None: q = q @ M
        hh = h - rd
        if taper:
            s = 1 - taper * np.clip((q[:, 2] / h[2] + 1) / 2, 0, 1); d = np.abs(q) - np.stack([hh[0] * s, hh[1] * s, np.full(len(q), hh[2], F)], 1)
        else: d = np.abs(q) - hh
        return np.linalg.norm(np.maximum(d, 0), axis=1) + np.minimum(d.max(1), 0) - rd
    f.bs = (c, float(np.linalg.norm(h))); f.pr = (2, [*c, *h, rd, taper, *_m(M)]); return f
def cyl(c, r, h, rd=.01, rot=None, r2=None):
    """rounded cylinder/cone along local z, half height h, r at bottom, r2 at top"""
    c = np.array(c, F); M = _rot(rot); r2 = r if r2 is None else r2
    def f(P):
        q = P - c
        if M is not None: q = q @ M
        t = np.clip((q[:, 2] / h + 1) / 2, 0, 1); R = r + (r2 - r) * t
        dx = np.hypot(q[:, 0], q[:, 1]) - (R - rd); dz = np.abs(q[:, 2]) - (h - rd)
        return np.hypot(np.maximum(dx, 0), np.maximum(dz, 0)) + np.minimum(np.maximum(dx, dz), 0) - rd
    f.bs = (c, math.hypot(max(r, r2), h)); f.pr = (3, [*c, r, h, rd, r2, *_m(M)]); return f
def tor(c, R, r, rot=None, sc=(1, 1), arc=None):
    """torus in local xy, sc squashes the ring, arc=(from,to) degrees keeps part of it"""
    c = np.array(c, F); M = _rot(rot)
    def f(P):
        q = P - c
        if M is not None: q = q @ M
        x, y = q[:, 0] / sc[0], q[:, 1] / sc[1]
        if arc:
            m = math.radians((arc[0] + arc[1]) / 2); h = math.radians((arc[1] - arc[0]) / 2)
            a = np.clip((np.arctan2(y, x) - m + math.pi) % (2 * math.pi) - math.pi, -h, h)
            rr = r(np.abs(a) / h) if callable(r) else r
            return np.sqrt((x - R * np.cos(a + m))**2 + (y - R * np.sin(a + m))**2 + q[:, 2]**2) - rr
        return np.hypot(np.hypot(x, y) - R, q[:, 2]) - r
    f.bs = (c, (R + (.1 if callable(r) else r)) * max(max(sc), 1)); tb = [float(v) for v in r(np.linspace(0, 1, 17))] if callable(r) else [r]; f.pr = (4, [*c, R, sc[0], sc[1], 1 if arc else 0, *(arc or (0, 0)), *_m(M), 0, *tb]); return f
def tri(a, b, c, th):
    a, b, c = (np.array(v, F) for v in (a, b, c)); ba, cb, ac = b - a, c - b, a - c; n = np.cross(ba, ac)
    def f(P):
        pa, pb, pc = P - a, P - b, P - c
        s = np.sign(pa @ np.cross(ba, n)) + np.sign(pb @ np.cross(cb, n)) + np.sign(pc @ np.cross(ac, n))
        def e(p, v): t = np.clip((p @ v) / (v @ v), 0, 1); w = p - t[:, None] * v; return (w * w).sum(1)
        return np.sqrt(np.where(s < 2, np.minimum(np.minimum(e(pa, ba), e(pb, cb)), e(pc, ac)), (pa @ n)**2 / (n @ n))) - th
    m = (a + b + c) / 3; f.bs = (m, float(max(np.linalg.norm(v - m) for v in (a, b, c))) + th); f.pr = (5, [*a, *b, *c, th]); return f

class Shape:
    def __init__(s, name): s.name = name; s.p = []; s.bones = []; s.disp = None; s.post = None; s.b = None
    def add(s, f, col, k=.01, bone=None, op=1, fur=0., em=0., gl=.15, tint=0., mir=False, mt=None, flow=None):
        """op=-1 carves. mir also adds the x-mirrored copy (bone names ending _L become _R)"""
        bone = bone or s.b
        s.p.append(dict(f=f, bs=f.bs, col=srgb2lin(col), k=k, bone=bone, op=op, fur=fur, em=em, gl=gl, tint=tint, src=tuple(col), mt=mt, flow=flow, mx=False))
        if mir:
            m = np.array([-1, 1, 1], F); g = lambda P, f=f: f(P * m); g.bs = (f.bs[0] * m, f.bs[1])
            g.pr = f.pr; s.p.append(dict(s.p[-1], f=g, bs=g.bs, mx=True, bone=bone[:-1] + "R" if bone and bone.endswith("_L") else bone))
        return s
    def bone(s, n, h, t, parent=None, mir=False):
        s.bones.append((n, h, t, parent))
        if mir:
            q = lambda v: (-v[0], v[1], v[2]); r = lambda x: x[:-1] + "R" if x and x.endswith("_L") else x
            s.bones.append((r(n), q(h), q(t), r(parent)))
        return s
    def field(s, P, near=None):
        d = np.full(len(P), 9, F)
        for p in s.p:
            if near is not None:
                c, r = p["bs"]
                if np.linalg.norm(np.clip(c, near[0], near[1]) - c) > r + p["k"] + .02 and p["op"] < 0: continue
                if np.linalg.norm(np.clip(c, near[0], near[1]) - c) > r + p["k"] + near[2]: continue
            e = p["f"](P).astype(F); k = p["k"]
            if p["op"] > 0:
                if k > 0: h = np.clip(.5 + .5 * (e - d) / k, 0, 1); d = e + (d - e) * h - k * h * (1 - h)
                else: d = np.minimum(d, e)
            else:
                e = -e
                if k > 0: h = np.clip(.5 - .5 * (e - d) / k, 0, 1); d = e + (d - e) * h + k * h * (1 - h)
                else: d = np.maximum(d, e)
        if s.disp is not None: d = d + s.disp(P)
        return d
    def bounds(s):
        lo = np.min([p["bs"][0] - p["bs"][1] for p in s.p if p["op"] > 0], 0); hi = np.max([p["bs"][0] + p["bs"][1] for p in s.p if p["op"] > 0], 0)
        return lo - .04, hi + .04
    def mesh(s, vox):
        lo, hi = s.bounds(); B = 16; nb = np.ceil((hi - lo) / (vox * B)).astype(int); n = nb * B + 1
        A = np.full(tuple(n), vox * 6, F); bs = vox * B
        g = np.stack(np.meshgrid(*[np.arange(B + 1)] * 3, indexing="ij"), -1).reshape(-1, 3).astype(F) * vox
        cs = np.stack(np.meshgrid(*[np.arange(k) for k in nb], indexing="ij"), -1).reshape(-1, 3)
        cen = (lo + (cs + .5) * bs).astype(F); keep = np.abs(s.field(cen)) < bs * 1.25 + .03
        inside = s.field(cen) < 0
        for c, i in zip(cs[~keep], inside[~keep]):
            if i: A[tuple(slice(k * B, k * B + B + 1) for k in c)] = -vox * 6
        for c in cs[keep]:
            o = (lo + c * bs).astype(F); v = s.field(g + o, (o, o + bs, bs)).reshape(B + 1, B + 1, B + 1)
            sl = tuple(slice(k * B, k * B + B + 1) for k in c); A[sl] = v
        V, Q = surface_nets(A, lo, vox); return islands(V, Q)

def islands(V, Q, keep=.006):
    """drops loose crumbs smaller than a fraction of the biggest shell"""
    lab = np.arange(len(V)); e = np.concatenate([Q[:, [0, 1]], Q[:, [1, 2]], Q[:, [2, 3]], Q[:, [3, 0]]])
    while True:
        l0 = lab.copy(); m = np.minimum(lab[e[:, 0]], lab[e[:, 1]]); np.minimum.at(lab, e[:, 0], m); np.minimum.at(lab, e[:, 1], m); lab = lab[lab]; lab = lab[lab]
        if (l0 == lab).all(): break
    n = np.bincount(lab, minlength=len(V)); ok = n[lab] >= max(60, n.max() * keep); idx = np.cumsum(ok) - 1; return V[ok], idx[Q[ok[Q[:, 0]]]]

def unpinch(A, vox):
    """fills spots where the surface would touch itself along an edge or at a corner, so the mesh stays clean"""
    e = -vox * .05
    for it in range(12):
        ch = 0
        for u, v in ((0, 1), (0, 2), (1, 2)):
            def sl(i, j): q = [slice(None)] * 3; q[u] = slice(1, None) if i else slice(0, -1); q[v] = slice(1, None) if j else slice(0, -1); return tuple(q)
            S = A < 0; a, b, c, d = S[sl(0, 0)], S[sl(1, 0)], S[sl(0, 1)], S[sl(1, 1)]
            m = a & d & ~b & ~c; ch += int(m.sum()); w = A[sl(1, 0)]; w[m] = e
            m = ~a & ~d & b & c; ch += int(m.sum()); w = A[sl(0, 0)]; w[m] = e
        S = A < 0; k = lambda i, j, l: tuple(slice(1, None) if q else slice(0, -1) for q in (i, j, l))
        tot = sum(S[k(i, j, l)].astype(np.int8) for i in (0, 1) for j in (0, 1) for l in (0, 1))
        for c in ((0, 0, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1)):
            o = tuple(1 - q for q in c); m = (tot == 2) & S[k(*c)] & S[k(*o)]; ch += int(m.sum())
            for r in ((o[0], c[1], c[2]), (o[0], o[1], c[2])): w = A[k(*r)]; w[m] = e
            m = (tot == 6) & ~S[k(*c)] & ~S[k(*o)]; ch += int(m.sum()); w = A[k(*c)]; w[m] = e
        if not ch: break
    return A

def surface_nets(A, lo, vox):
    A = unpinch(A, vox); n = np.array(A.shape); S = A < 0
    c = S[:-1, :-1, :-1].astype(np.int8)
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                if dx + dy + dz: c = c + S[dx:n[0] - 1 + dx, dy:n[1] - 1 + dy, dz:n[2] - 1 + dz]
    act = (c > 0) & (c < 8); idx = -np.ones(act.shape, np.int64); ijk = np.argwhere(act); idx[act] = np.arange(len(ijk))
    pos = np.zeros((len(ijk), 3), np.float64); cnt = np.zeros(len(ijk))
    i, j, k = ijk.T
    for a in range(3):
        b, e = [(1, 2), (0, 2), (0, 1)][a]
        for u in (0, 1):
            for v in (0, 1):
                o = [0, 0, 0]; o[b] = u; o[e] = v; p = [i + o[0], j + o[1], k + o[2]]; q = list(p); q[a] = q[a] + 1
                f0 = A[tuple(p)]; f1 = A[tuple(q)]; m = (f0 < 0) != (f1 < 0); t = np.where(m, f0 / np.where(m, f0 - f1, 1), 0)
                w = np.array(o, float)[None].repeat(len(ijk), 0); w[:, a] = t; pos[m] += w[m]; cnt[m] += 1
    V = lo + (ijk + pos / cnt[:, None]) * vox; Q = []
    for a in range(3):
        b, e = [(1, 2), (2, 0), (0, 1)][a]
        s0 = [slice(None)] * 3; s1 = [slice(None)] * 3; s0[a] = slice(0, -1); s1[a] = slice(1, None)
        x0, x1 = S[tuple(s0)], S[tuple(s1)]; ed = np.argwhere(x0 != x1); ok = (ed[:, b] > 0) & (ed[:, e] > 0) & (ed[:, b] < n[b] - 1) & (ed[:, e] < n[e] - 1); ed = ed[ok]
        def at(db, de): p = ed.copy(); p[:, b] -= db; p[:, e] -= de; return idx[p[:, 0], p[:, 1], p[:, 2]]
        q = np.stack([at(1, 1), at(0, 1), at(0, 0), at(1, 0)], 1); fl = ~x0[ed[:, 0], ed[:, 1], ed[:, 2]]
        q[fl] = q[fl][:, ::-1]; Q.append(q)
    Q = np.concatenate(Q); return V, Q[(Q >= 0).all(1)]

# ---------- blender glue
def new_mesh(name, V, Q):
    m = bpy.data.meshes.new(name); m.vertices.add(len(V)); m.vertices.foreach_set("co", V.astype(F).ravel())
    m.loops.add(Q.size); m.loops.foreach_set("vertex_index", Q.astype(np.int32).ravel()); m.polygons.add(len(Q))
    m.polygons.foreach_set("loop_start", np.arange(0, Q.size, Q.shape[1], dtype=np.int32)); m.update(calc_edges=True); m.validate()
    o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o); return o
def only(*obs):
    bpy.context.view_layer.update()
    for o in list(bpy.context.view_layer.objects):
        if o: o.select_set(False)
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[-1]
def smooth(o): o.data.polygons.foreach_set("use_smooth", np.ones(len(o.data.polygons), bool)); o.data.update()
def verts(o): a = np.empty(len(o.data.vertices) * 3, F); o.data.vertices.foreach_get("co", a); return a.reshape(-1, 3)
def tris(o): o.data.calc_loop_triangles(); return len(o.data.loop_triangles)
def owners(s, P):
    """distance to every shape, where parts that were carved away no longer count"""
    D = np.full((len(P), len(s.p)), 9, F)
    for i, p in enumerate(s.p):
        d = p["f"](P); d = np.where(np.isfinite(d), d, 9)
        if p["op"] > 0: D[:, i] = d
        else:
            for j in range(i):
                if s.p[j]["op"] > 0: D[:, j] = np.maximum(D[:, j], -d)
            D[:, i] = np.abs(d)
    return D
def paint(s, o):
    P = verts(o); n = np.empty(len(P) * 3, F); o.data.vertices.foreach_get("normal", n); n = n.reshape(-1, 3)
    D = owners(s, P); tp = np.array([max(s.tau * .55, min(p["k"], .08) * .30) for p in s.p]); j = D.argmin(1)
    W = np.exp(-np.minimum((D - D.min(1, keepdims=True)) / np.minimum(tp[None], tp[j][:, None]), 60)); W /= W.sum(1, keepdims=True)
    col = W @ np.stack([p["col"] for p in s.p]); ex = W @ np.array([[p["fur"], p["em"], p["gl"], p["tint"]] for p in s.p])
    if s.post: col, ex = s.post(P, n, col, ex)
    a = o.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", np.c_[np.clip(col, 0, 1), ex[:, 0]].astype(F).ravel())
    a = o.data.color_attributes.new("Ext", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", np.c_[ex[:, 1:4], np.ones(len(P))].astype(F).ravel())
def decimate(o, n, sym=False):
    m = o.modifiers.new("d", "DECIMATE"); m.ratio = min(1, n / tris(o)); m.use_collapse_triangulate = True
    if sym: m.use_symmetry = True; m.symmetry_axis = "X"
    only(o); bpy.ops.object.modifier_apply(modifier="d")
def holes(o, close=False):
    """counts open edges, and closes them when asked"""
    import bmesh; bm = bmesh.new(); bm.from_mesh(o.data); e = [x for x in bm.edges if x.is_boundary]; n = len(e)
    if n and close:
        bmesh.ops.remove_doubles(bm, verts=list({v for x in e for v in x.verts}), dist=1e-5); e = [x for x in bm.edges if x.is_boundary]; bmesh.ops.holes_fill(bm, edges=e, sides=0); q = [f for f in bm.faces if len(f.verts) > 3]
        if q: bmesh.ops.triangulate(bm, faces=q)
        bm.to_mesh(o.data); o.data.update()
    bm.free(); return n
def unfold(s, o):
    """triangles that ended up inside out after the clean-up are turned the right way round"""
    me = o.data; n = len(me.polygons); vi = np.empty(n * 3, np.int32); me.loops.foreach_get("vertex_index", vi); P = verts(o)[vi.reshape(-1, 3)]; N = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); c = P.mean(1); h = s.tau * .8
    G = np.stack([s.field((c + d).astype(F)) - s.field((c - d).astype(F)) for d in np.eye(3) * h], 1); bad = np.where((N * G).sum(1) < -.15 * np.linalg.norm(N, axis=1) * np.linalg.norm(G, axis=1))[0]
    for i in bad: me.polygons[int(i)].flip()
    me.update(); return len(bad)
def build(s, vox, n, sym=False, tau=None, detail=()):
    """keeps finished shapes on disk so only changed ones are made again"""
    import hashlib; key = hashlib.md5(repr((s.name, round(vox, 6), n, sym, tau, detail, getattr(s, "hard", 0), [(p["f"].pr, p["k"], p["op"], p["mx"]) for p in s.p])).encode()).hexdigest()[:16]
    d = os.path.join(os.path.dirname(os.path.abspath(__file__)), "cache"); os.makedirs(d, exist_ok=True); path = os.path.join(d, f"{s.name}_{key}.blend"); s.tau = tau or vox * 1.3
    if os.path.exists(path) and not os.environ.get("FRESH"):
        with bpy.data.libraries.load(path) as (a, b): b.objects = list(a.objects)
        o = b.objects[0]; bpy.context.scene.collection.objects.link(o)
        if holes(o): bpy.data.objects.remove(o); h, l = build_new(s, vox, n, sym, tau, detail); print("      open edges left", holes(l), "turned", unfold(s, l), flush=True); bpy.data.libraries.write(path, {l}); return h, l
        k = unfold(s, o); print(f"SHAPE {s.name} cached lo {tris(o)} turned {k}", flush=True); return None, o
    h, l = build_new(s, vox, n, sym, tau, detail); bpy.data.libraries.write(path, {l}); k = unfold(s, l); print(f"      turned {k}", flush=True); return h, l
def build_new(s, vox, n, sym=False, tau=None, detail=()):
    """returns (high, low) objects with paint on the high one and unwrapped uvs on the low one"""
    s.tau = tau or vox * 1.3; t = time.time(); V, Q = s.mesh(vox); hi = None; lo = new_mesh(s.name, V, Q); decimate(lo, n, sym); holes(lo, True); smooth(lo); lo.data.name = s.name
    lo.data.uv_layers.new(name="UVMap"); only(lo); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=.004); bpy.ops.object.mode_set(mode="OBJECT")
    if detail: scale_uv(lo, detail)
    if getattr(s, 'hard', 0): lo.data.set_sharp_from_angle(angle=math.radians(s.hard))
    print(f"SHAPE {s.name} hi {len(Q)} lo {tris(lo)} {time.time() - t:.1f}s", flush=True); return hi, lo
def scale_uv(o, detail):
    """give uv islands that sit inside (centre, radius) more texture space"""
    me = o.data; nl = len(me.loops); uv = np.empty(nl * 2, F); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    li = np.empty(nl, np.int32); me.loops.foreach_get("vertex_index", li); P = verts(o); key = {}; par = list(range(len(me.polygons)))
    def find(a):
        while par[a] != a: par[a] = par[par[a]]; a = par[a]
        return a
    for p in me.polygons:
        for l in p.loop_indices:
            k = (int(li[l]), round(float(uv[l, 0]), 4), round(float(uv[l, 1]), 4)); q = key.setdefault(k, p.index); a, b = find(p.index), find(q)
            if a != b: par[a] = b
    grp = {}
    for p in me.polygons: grp.setdefault(find(p.index), []).append(p)
    for ps in grp.values():
        ls = [l for p in ps for l in p.loop_indices]; c = P[li[ls]].mean(0)
        for cc, r, sc in detail:
            if np.linalg.norm(c - np.array(cc)) < r or np.linalg.norm(c * [-1, 1, 1] - np.array(cc)) < r: uv[ls] = uv[ls].mean(0) + (uv[ls] - uv[ls].mean(0)) * sc; break
    me.uv_layers[0].data.foreach_set("uv", uv.ravel())
def pack(lows, margin=.004, scales=None):
    """packs the uvs of several objects into one square"""
    U = []; T = []; base = 0; loops = []
    for i, o in enumerate(lows):
        me = o.data; uv = np.empty(len(me.loops) * 2, F); me.uv_layers[0].data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
        # equalise texel density first
        t = np.empty(len(me.polygons) * 3, np.int32); me.polygons.foreach_get("vertices", t); P = verts(o)[t.reshape(-1, 3)]; a3 = np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1).sum()
        q = uv.reshape(-1, 3, 2); a, b = q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]; a2 = np.abs(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]).sum()
        U.append(uv * math.sqrt(a3 / a2) * (scales[i] if scales else 1) + [i * 10, 0])
    cu = np.concatenate(U); nv = len(cu); _, first, inv = np.unique(np.round(cu * 2e4).astype(np.int64), axis=0, return_index=True, return_inverse=True); inv = inv.reshape(-1, 3); vc = cu[first]
    dg = (inv[:, 0] == inv[:, 1]) | (inv[:, 1] == inv[:, 2]) | (inv[:, 0] == inv[:, 2]); n0 = len(vc); inv[dg] = n0 + np.arange(dg.sum() * 3).reshape(-1, 3); vc = np.concatenate([vc, cu.reshape(-1, 3, 2)[dg].reshape(-1, 2) + np.tile([[0, 0], [1e-4, 0], [0, 1e-4]], (int(dg.sum()), 1))])
    # triangles that share all three corners would be dropped by blender: give repeats their own corners
    so = np.sort(inv, 1); _, fi = np.unique(so, axis=0, return_index=True); dup = np.ones(len(inv), bool); dup[fi] = False; n0 = len(vc); inv[dup] = n0 + np.arange(dup.sum() * 3).reshape(-1, 3); vc = np.concatenate([vc, cu.reshape(-1, 3, 2)[dup].reshape(-1, 2)])
    m = bpy.data.meshes.new("pk"); m.vertices.add(len(vc)); m.vertices.foreach_set("co", np.c_[vc, np.zeros(len(vc))].astype(F).ravel())
    m.loops.add(nv); m.loops.foreach_set("vertex_index", inv.ravel().astype(np.int32)); m.polygons.add(nv // 3); m.polygons.foreach_set("loop_start", np.arange(0, nv, 3, dtype=np.int32)); m.update(calc_edges=True)
    o = bpy.data.objects.new("pk", m); bpy.context.scene.collection.objects.link(o); m.uv_layers.new(name="u"); m.uv_layers[0].data.foreach_set("uv", cu.astype(F).ravel()); only(o)
    bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, margin=margin, margin_method="FRACTION", shape_method=os.environ.get("PACK", "CONCAVE")); bpy.ops.object.mode_set(mode="OBJECT")
    m = o.data; assert len(m.loops) == nv, (len(m.loops), nv); r = np.empty(nv * 2, F); m.uv_layers[0].data.foreach_get("uv", r); r = r.reshape(-1, 2); k = 0
    for l in lows: c = len(l.data.loops); l.data.uv_layers[0].data.foreach_set("uv", r[k:k + c].ravel()); l.data.update(); k += c
    bpy.data.objects.remove(o)

def hi_material(size):
    m = bpy.data.materials.new("Hi"); m.use_nodes = True; nt = m.node_tree; N, L = nt.nodes, nt.links; N.clear()
    def nd(t, **k):
        x = N.new(t)
        for a, v in k.items(): setattr(x, a, v)
        return x
    col, ext = nd("ShaderNodeVertexColor", layer_name="Col"), nd("ShaderNodeVertexColor", layer_name="Ext"); tc = nd("ShaderNodeTexCoord"); mp = nd("ShaderNodeMapping"); L.new(tc.outputs["Object"], mp.inputs[0])
    mp.inputs["Scale"].default_value = (1, 1, .35)
    fur = nd("ShaderNodeTexNoise"); fur.inputs["Scale"].default_value = 60 / size; fur.inputs["Detail"].default_value = 4; L.new(mp.outputs[0], fur.inputs["Vector"])
    big = nd("ShaderNodeTexNoise"); big.inputs["Scale"].default_value = 7 / size; big.inputs["Detail"].default_value = 6; L.new(tc.outputs["Object"], big.inputs["Vector"])
    def mr(src, a, b, c, d): x = nd("ShaderNodeMapRange"); L.new(src, x.inputs[0]); [setattr(x.inputs[i + 1], "default_value", v) for i, v in enumerate((a, b, c, d))]; return x.outputs[0]
    def mth(op, a, b=None):
        x = nd("ShaderNodeMath", operation=op)
        for i, v in enumerate((a, b)):
            if v is None: continue
            if isinstance(v, (int, float)): x.inputs[i].default_value = v
            else: L.new(v, x.inputs[i])
        return x.outputs[0]
    def lerp(t, a, b): return mth("ADD", mth("MULTIPLY", mth("SUBTRACT", 1, t), a), mth("MULTIPLY", t, b))
    ao = nd("ShaderNodeAmbientOcclusion", samples=12); ao.inputs["Distance"].default_value = .22 * size
    geo = nd("ShaderNodeNewGeometry"); pt = geo.outputs["Pointiness"]
    v = mth("MULTIPLY", lerp(col.outputs["Alpha"], 1, mr(fur.outputs[0], .3, .7, .62, 1.32)), mr(big.outputs[0], .3, .7, .84, 1.14))
    v = mth("MULTIPLY", v, mr(ao.outputs["AO"], 0, 1, .42, 1.04)); v = mth("MULTIPLY", v, mr(pt, .42, .5, .72, 1.0)); v = mth("MULTIPLY", v, mr(pt, .5, .58, 1.0, 1.38))
    sc = nd("ShaderNodeVectorMath", operation="SCALE"); L.new(col.outputs["Color"], sc.inputs[0]); L.new(v, sc.inputs["Scale"])
    e1 = nd("ShaderNodeEmission"); L.new(sc.outputs[0], e1.inputs[0]); e2 = nd("ShaderNodeEmission"); L.new(ext.outputs["Color"], e2.inputs[0])
    bp = nd("ShaderNodeBump"); bp.inputs["Distance"].default_value = .006 * size; h = mth("ADD", mth("MULTIPLY", fur.outputs[0], col.outputs["Alpha"]), mth("MULTIPLY", big.outputs[0], .35)); L.new(h, bp.inputs["Height"]); bp.inputs["Strength"].default_value = .9
    df = nd("ShaderNodeBsdfDiffuse"); L.new(bp.outputs[0], df.inputs["Normal"]); out = nd("ShaderNodeOutputMaterial")
    def setsize(z): fur.inputs["Scale"].default_value = 60 / z; big.inputs["Scale"].default_value = 7 / z; ao.inputs["Distance"].default_value = .22 * z; bp.inputs["Distance"].default_value = .006 * z
    return m, dict(alb=e1, ext=e2, nrm=df, size=setsize), out, L
def bake(pairs, name, res, out, size=1., samples=20, tint_alpha=True):
    """bakes [(hi, lo)] into name_a.png (rgb colour, a = tint mask) and name_n.png (rg normal, b glow, a gloss)"""
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = samples; b = sc.render.bake
    b.use_selected_to_active = True; b.margin = 6; b.use_clear = False; hm, sh, om, L = hi_material(size or 1.)
    lm = bpy.data.materials.new(name); lm.use_nodes = True; t = lm.node_tree.nodes.new("ShaderNodeTexImage"); lm.node_tree.nodes.active = t
    for h, l in pairs:
        for o, m in ((h, hm), (l, lm)): o.data.materials.clear(); o.data.materials.append(m)
        h.hide_render = l.hide_render = True
    im = {}
    for k in ("alb", "ext", "nrm"):
        i = im[k] = bpy.data.images.new(name + k, res, res, alpha=True, float_buffer=False); i.colorspace_settings.name = "sRGB" if k == "alb" else "Non-Color"; i.generated_color = (.5, .5, 1, 1) if k == "nrm" else (0, 0, 0, 1)
        t.image = i; L.new(sh[k].outputs[0], om.inputs[0]); sc.cycles.samples = samples if k == "alb" else 4
        for h, l in pairs:
            d = max(h.dimensions)
            if size is None: sh["size"](min(max(d, .35), 2.2))
            b.cage_extrusion = d * .018; b.max_ray_distance = d * .05; h.hide_render = l.hide_render = False; only(h, l)
            bpy.ops.object.bake(type="NORMAL" if k == "nrm" else "EMIT"); h.hide_render = l.hide_render = True
    def px(k): a = np.empty(res * res * 4, F); im[k].pixels.foreach_get(a); return (np.clip(a.reshape(res, res, 4)[::-1], 0, 1) * 255 + .5).astype(np.uint8)
    A, E, N = px("alb"), px("ext"), px("nrm")
    write_png(os.path.join(out, name + "_a.png"), np.dstack([A[..., :3], E[..., 2] if tint_alpha else np.full((res, res), 255, np.uint8)]))
    write_png(os.path.join(out, name + "_n.png"), np.dstack([N[..., :2], E[..., 0], E[..., 1]]))
    print("BAKED", name, flush=True)
def skin(s, lo):
    """armature from s.bones, weights from which shape each vertex belongs to"""
    ad = bpy.data.armatures.new(s.name + "Rig"); arm = bpy.data.objects.new(s.name + "Rig", ad); bpy.context.scene.collection.objects.link(arm); only(arm); bpy.ops.object.mode_set(mode="EDIT")
    for n, h, t, p in s.bones:
        b = ad.edit_bones.new(n); b.head = h; b.tail = t
        if p: b.parent = ad.edit_bones[p]
    bpy.ops.object.mode_set(mode="OBJECT"); names = [b[0] for b in s.bones]; P = verts(lo)
    D = owners(s, P)[:, [i for i, p in enumerate(s.p) if p["op"] > 0]]; own = np.array([names.index(p["bone"]) for p in s.p if p["op"] > 0]); W = np.exp(-np.minimum((D - D.min(1, keepdims=True)) / s.wt, 60))
    B = np.stack([W[:, own == i].max(1) if (own == i).any() else np.zeros(len(P)) for i in range(len(names))], 1); th = np.sort(B, 1)[:, -min(4, B.shape[1])][:, None]; B = np.where(B < np.maximum(th, .02), 0, B); B /= B.sum(1, keepdims=True)
    for i, n in enumerate(names):
        g = lo.vertex_groups.new(name=n)
        for v in np.nonzero(B[:, i])[0]: g.add([int(v)], float(B[v, i]), "REPLACE")
    lo.parent = arm; m = lo.modifiers.new("Armature", "ARMATURE"); m.object = arm; return arm
def export(path, *obs):
    only(*obs)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False, bake_anim=False, mesh_smooth_type="FACE", use_tspace=False, path_mode="STRIP")
MATS = {}; SPECIAL = {}
def material(nm, i, p):
    # what is this form made of? first a direct choice, then the model's own list, then the colour, then a good guess
    if p["mt"]: return p["mt"]
    c = tuple(round(v, 3) for v in p["src"]); q = SPECIAL.get(nm, {})
    if c in q: return q[c]
    if c in MATS: return MATS[c]
    if p["em"] > .3: return "glow"
    if p["fur"] >= .65: return "fur"
    r, g, b = c; sat = (max(c) - min(c)) / max(max(c), 1e-3)
    if p["gl"] >= .55 and sat > .45 and r > .6 and g > .45: return "gold"
    if p["gl"] >= .45 and sat < .3: return "iron"
    if .25 <= p["fur"] < .65 and r > g > b: return "wood"
    return "skin"
def dump(path, items):
    # writes shapes and finished low-poly meshes for the pixel painter
    st = lambda t: struct.pack("<i", len(t.encode())) + t.encode(); seen = {}
    with open(path, "wb") as fo:
        fo.write(struct.pack("<ii", 0x31504242, len(items)))
        for s, o in items:
            lo, hi = s.bounds(); fo.write(st(s.name) + struct.pack("<6f", *lo, *hi)); m = getattr(s.post, "spec", None) or getattr(s, "moss", None)
            fo.write(struct.pack("<i", 1 if m else 0)); 
            if m: fo.write(struct.pack("<fi3ff", m[0], m[1], *srgb2lin(m[2]), m[3] if len(m) > 3 else -99))
            fo.write(struct.pack("<i", len(s.p)))
            for i, p in enumerate(s.p):
                t, a = p["f"].pr; mt = material(s.name, i, p); seen.setdefault(mt, set()).add(s.name); fo.write(struct.pack("<ii", t, len(a)) + struct.pack("<%df" % len(a), *a) + struct.pack("<iif3f4f", 1 if p["mx"] else 0, p["op"], p["k"], *p["col"], p["fur"], p["em"], p["gl"], p["tint"]) + st(mt))
                fl = p["flow"]; fo.write(struct.pack("<i3f", 1 if fl else 0, *(fl or (0, 0, 0))) + struct.pack("<4f", *p["bs"][0], p["bs"][1]))
            me = o.data; me.calc_tangents(uvmap=me.uv_layers[0].name); n = len(me.loops); assert all(len(q.vertices) == 3 for q in me.polygons)
            def ar(at, k, src): a = np.empty(n * k, F); src.foreach_get(at, a); return a.reshape(n, k)
            vi = np.empty(n, np.int32); me.loops.foreach_get("vertex_index", vi); D = np.hstack([verts(o)[vi], ar("normal", 3, me.loops), ar("tangent", 3, me.loops), ar("bitangent_sign", 1, me.loops), ar("uv", 2, me.uv_layers[0].data)]).astype("<f4")
            fo.write(struct.pack("<i", n // 3) + D.tobytes()); me.free_tangents()
    print("DUMP", os.path.basename(path), {k: len(v) for k, v in seen.items()}, flush=True)
def reset(): bpy.ops.wm.read_factory_settings(use_empty=True)
def character(s, vox, n, res, out, sym=True, tau=None, wt=.03, detail=(), size=1.):
    reset(); s.wt = wt; hi, lo = build(s, vox, n, sym, tau, detail); pack([lo], .0022); dump(os.path.join(out, s.name + '.bbp'), [(s, lo)]); arm = skin(s, lo); export(os.path.join(out, s.name + ".fbx"), lo, arm)

def kit(name, shapes, res, out, margin=.0011):
    """shapes: [(Shape, tris, uv scale)] all sharing one texture, exported as separate meshes in one file"""
    reset(); pairs = []; sc = []
    for s, n, u in shapes:
        lo, hi = s.bounds(); vox = float((hi - lo).max()) / 190; s.hard = 40; h, l = build(s, vox, n, False, getattr(s, "tau", None) or vox * 1.2); pairs.append((h, l)); sc.append(u)
    pack([l for _, l in pairs], margin, sc); print("PACKED", flush=True); dump(os.path.join(out, name + '.bbp'), [(s, l) for (s, _, _), (_, l) in zip(shapes, pairs)])
    export(os.path.join(out, name + ".fbx"), *[l for _, l in pairs])
