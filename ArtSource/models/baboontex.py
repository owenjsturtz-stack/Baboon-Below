import bpy, os, sys, numpy as np; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sdfkit import write_png
D = os.environ.get("BABOON_VR", "./")  # the folder with the baboon's Blender file
def load(p, cs): i = bpy.data.images.load(p); i.colorspace_settings.name = "Non-Color"; a = np.empty(len(i.pixels), np.float32); i.pixels.foreach_get(a); w, h = i.size; return a.reshape(h, w, 4)[::-1]
a = load(D + "Baboon_Albedo.png", 0)[..., :3]; n = load(D + "Baboon_Normal.png", 0)[..., :3]
ss = lambda x, lo, hi: (lambda t: t * t * (3 - 2 * t))(np.clip((x - lo) / (hi - lo), 0, 1))
mx = a.max(-1); mn = a.min(-1); sat = (mx - mn) / np.maximum(mx, 1e-3); rg = (a[..., 0] - a[..., 1]) / np.maximum(a[..., 0], 1e-3)
m = ss(sat, .28, .42) * ss(rg, .40, .30) * ss(mx, .10, .2); c = np.clip((a ** .92) * 1.14, 0, 1); g = c.mean(-1, keepdims=True); c = np.clip(g + (c - g) * 1.15, 0, 1)
eye = ss(mx, .62, .72) * ss(sat, .30, .22) + ss(sat, .7, .8) * ss(rg, .35, .45); gloss = np.clip(.18 + .5 * eye + .22 * (1 - m) * (mx < .4), 0, 1)
q = lambda x: (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8); write_png(sys.argv[-1] + "/Baboon_a.png", np.dstack([q(c), q(m)])); write_png(sys.argv[-1] + "/Baboon_n.png", np.dstack([q(n[..., 0]), q(n[..., 1]), q(m * 0), q(gloss)])); print("OK", m.mean())
