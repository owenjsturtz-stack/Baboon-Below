"""App icon: the baboon with a club and the golden banana."""
import bpy, sys, os, math
from mathutils import Vector, Matrix, Euler
a = sys.argv[sys.argv.index("--") + 1:]; out, png = a[0], a[1]; RES = int(a[2]) if len(a) > 2 else 1024
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene
s.render.engine = "CYCLES"; s.cycles.device = "CPU"; s.cycles.samples = 48; s.cycles.use_denoising = True; s.view_settings.view_transform = "Standard"
w = bpy.data.worlds.new("w"); s.world = w; w.use_nodes = True; bg = next((n for n in w.node_tree.nodes if n.type == "BACKGROUND"), None) or w.node_tree.nodes.new("ShaderNodeBackground"); bg.inputs[0].default_value = (.20, .34, .36, 1); bg.inputs[1].default_value = .7
def mat(f, glow=3):
    m = bpy.data.materials.new(f); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; p = next(q for q in N if q.type == "BSDF_PRINCIPLED"); p.inputs["Roughness"].default_value = .5
    A = N.new("ShaderNodeTexImage"); A.image = bpy.data.images.load(os.path.join(out, f + "_a.png")); A.image.alpha_mode = "CHANNEL_PACKED"
    B = N.new("ShaderNodeTexImage"); B.image = bpy.data.images.load(os.path.join(out, f + "_n.png")); B.image.colorspace_settings.name = "Non-Color"; B.image.alpha_mode = "CHANNEL_PACKED"
    L.new(A.outputs[0], p.inputs["Base Color"]); sep = N.new("ShaderNodeSeparateColor"); L.new(B.outputs[0], sep.inputs[0]); cb = N.new("ShaderNodeCombineColor"); L.new(sep.outputs[0], cb.inputs[0]); L.new(sep.outputs[1], cb.inputs[1]); cb.inputs[2].default_value = 1
    nm = N.new("ShaderNodeNormalMap"); L.new(cb.outputs[0], nm.inputs["Color"]); L.new(nm.outputs[0], p.inputs["Normal"]); L.new(A.outputs[0], p.inputs["Emission Color"]); mu = N.new("ShaderNodeMath"); mu.operation = "MULTIPLY"; mu.inputs[1].default_value = glow; L.new(sep.outputs[2], mu.inputs[0]); L.new(mu.outputs[0], p.inputs["Emission Strength"]); return m
def load(f):
    b = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(out, f + ".fbx")); return [o for o in bpy.data.objects if o not in b]
new = load("Baboon"); arm = next(o for o in new if o.type == "ARMATURE"); mm = mat("Baboon")
for o in new:
    if o.type == "MESH":
        o.data.materials.clear(); o.data.materials.append(mm)
        if "LOD1" in o.name or "LOD2" in o.name: o.hide_render = True
print([b.name for b in arm.data.bones])
def rot(n, ax, deg):
    pb = arm.pose.bones[n]; bpy.context.view_layer.update(); M = arm.matrix_world @ pb.matrix; loc = M.to_translation(); R = Matrix.Translation(loc) @ Matrix.Rotation(math.radians(deg), 4, ax) @ Matrix.Translation(-loc); pb.matrix = arm.matrix_world.inverted() @ (R @ M); bpy.context.view_layer.update()
def reach(up, lo, hand, tgt):
    for _ in range(24):
        for n in (lo, up):
            pb = arm.pose.bones[n]; bpy.context.view_layer.update(); W = arm.matrix_world; o = W @ pb.head; h = W @ arm.pose.bones[hand].head; q = (h - o).rotation_difference(tgt - o); ax, an = q.to_axis_angle(); an = max(-.4, min(.4, an)); M = W @ pb.matrix; R = Matrix.Translation(o) @ Matrix.Rotation(an, 4, ax) @ Matrix.Translation(-o); pb.matrix = W.inverted() @ (R @ M)
    bpy.context.view_layer.update()
hd = arm.matrix_world @ arm.pose.bones["Head"].head; print("head", hd)
rot("Head", "X", -4); rot("Head", "Z", 12)
L = "UpperArm_L" if (arm.matrix_world @ arm.pose.bones["UpperArm_L"].head).x < 0 else "UpperArm_R"; R = "UpperArm_R" if L.endswith("L") else "UpperArm_L"
reach(R, R.replace("Upper", "Lower"), R.replace("UpperArm", "Hand"), hd + Vector((.235, -.24, -.045))); reach(L, L.replace("Upper", "Lower"), L.replace("UpperArm", "Hand"), hd + Vector((-.235, -.24, -.075)))
rh = arm.matrix_world @ arm.pose.bones[R.replace("UpperArm", "Hand")].tail; lh = arm.matrix_world @ arm.pose.bones[L.replace("UpperArm", "Hand")].tail
im = mat("Items", 1.2); items = load("Items")
for o in items:
    if o.type != "MESH": continue
    n = o.name.split(".")[0]; o.data.materials.clear(); o.data.materials.append(im)
    if n == "w_club":
        o.parent = None; o.matrix_world = Matrix.Translation(rh) @ Matrix.Rotation(math.radians(14), 4, "Y") @ Matrix.Rotation(math.radians(-90), 4, "X") @ Matrix.Scale(.62, 4)
    elif n == "i_golden":
        o.parent = None; o.matrix_world = Matrix.Translation(lh + Vector((.0, -.05, .0))) @ Matrix.Rotation(math.radians(-52), 4, "Y") @ Matrix.Scale(.95, 4)
    elif n == "h_crown":
        o.parent = None; o.matrix_world = Matrix.Translation(hd + Vector((.012, .0, .124))) @ Matrix.Rotation(math.radians(9), 4, "Y") @ Matrix.Scale(1.02, 4)
    else: o.hide_render = True
# background: warm glow in the middle, dark teal corners
pl = bpy.data.meshes.new("bg"); pl.from_pydata([(-4, 1.6, -4), (4, 1.6, -4), (4, 1.6, 4), (-4, 1.6, 4)], [], [(0, 1, 2, 3)]); po = bpy.data.objects.new("bg", pl); s.collection.objects.link(po); bm = bpy.data.materials.new("bg"); bm.use_nodes = True; N, K = bm.node_tree.nodes, bm.node_tree.links; [N.remove(n) for n in list(N)]; tc = N.new("ShaderNodeTexCoord"); vs = N.new("ShaderNodeVectorMath"); vs.operation = "DISTANCE"; vs.inputs[1].default_value = (0, 1.6, hd.z + .02); K.new(tc.outputs["Object"], vs.inputs[0]); mr = N.new("ShaderNodeMapRange"); mr.inputs[2].default_value = .75; K.new(vs.outputs["Value"], mr.inputs[0]); cr = N.new("ShaderNodeValToRGB"); cr.color_ramp.elements[0].color = (1.0, .52, .10, 1); cr.color_ramp.elements[1].color = (.012, .055, .060, 1); e = cr.color_ramp.elements.new(.45); e.color = (.42, .10, .035, 1); K.new(mr.outputs[0], cr.inputs[0]); em = N.new("ShaderNodeEmission"); K.new(cr.outputs[0], em.inputs[0]); mo = N.new("ShaderNodeOutputMaterial"); K.new(em.outputs[0], mo.inputs[0]); pl.materials.append(bm)
def light(k, e, loc, col, size=1):
    l = bpy.data.lights.new("l", k); l.energy = e; l.color = col; o = bpy.data.objects.new("l", l); s.collection.objects.link(o); o.location = loc
    if k == "AREA": l.size = size; o.rotation_euler = (hd - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
light("AREA", 62, (-.7, -1.7, hd.z + .55), (1, .92, .80), .7); light("AREA", 60, (1.5, .9, hd.z + .7), (1, .55, .2), .5); light("AREA", 34, (-1.4, .9, hd.z + .3), (.25, .9, 1), .5); light("AREA", 9, (.6, -1.5, hd.z - .5), (.6, .8, 1), .8)
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); s.collection.objects.link(cam); s.camera = cam; cam.data.lens = 100; t = hd + Vector((0, 0, .055)); cam.location = t + Vector((0, -2.05, -.05)); cam.rotation_euler = (t - cam.location).to_track_quat("-Z", "Y").to_euler()
s.render.resolution_x = s.render.resolution_y = RES; s.render.filepath = png; bpy.ops.render.render(write_still=True)
