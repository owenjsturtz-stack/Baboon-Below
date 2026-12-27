import bpy, sys, os
D = sys.argv[-1]
for n in "Gloop Rattler Flapjaw Sporeling Shellback Fuseling Hexer Skitter Mimic Mossjaw Magmaw King".split():
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.join(D, n + ".fbx"))
    for o in bpy.context.scene.objects:
        if o.type == "ARMATURE":
            print("BONE", n, "; ".join("%s(%s) u(%.2f,%.2f,%.2f)>(%.2f,%.2f,%.2f)" % (b.name, b.parent.name if b.parent else "-", -b.head_local.x, b.head_local.z, -b.head_local.y, -b.tail_local.x, b.tail_local.z, -b.tail_local.y) for b in o.data.bones if not n == "King"))
        if o.type == "MESH": xs = [v.co for v in o.data.vertices]; print("BONE", n, "SIZE x", round(min(-c.x for c in xs), 2), round(max(-c.x for c in xs), 2), "y", round(min(c.z for c in xs), 2), round(max(c.z for c in xs), 2), "z", round(min(-c.y for c in xs), 2), round(max(-c.y for c in xs), 2), len(o.data.polygons))
