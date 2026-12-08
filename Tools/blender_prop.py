# Blender-Skript (ohne Oberfläche): glTF laden, auf eine Dreieckszahl vereinfachen, als FBX ausgeben.
# Aufruf: Blender --factory-startup --disable-autoexec -b -P Tools/blender_prop.py -- <ein.gltf> <aus.fbx> <dreiecke> [<dreiecke_stufe1>]
# Besteht das Modell aus mehreren Objekten (Felsgruppe), bleibt jedes ein eigenes Objekt; die Dreieckszahl gilt je Objekt.
import bpy, sys

argv = sys.argv[sys.argv.index("--") + 1:]
src, dst, target = argv[0], argv[1], int(argv[2])
target1 = int(argv[3]) if len(argv) > 3 else 0

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)

meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
for o in meshes:
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)

def weld(o):
    # unverschweißte Scans lassen sich nicht vereinfachen: deckungsgleiche Punkte zuerst verbinden (UV-Nähte bleiben erhalten)
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.to_mesh(o.data)
    bm.free()

def decimate(o, goal):
    n = tris(o)
    if n <= goal:
        return
    weld(o)
    m = o.modifiers.new("Vereinfachen", "DECIMATE")
    m.ratio = max(goal / n, 0.002)
    m.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.modifier_apply(modifier=m.name)

report = []
extra = []
for o in meshes:
    before = tris(o)
    if target1 > 0:
        # grobe Stufe als Kopie mit Namenszusatz
        c = o.copy()
        c.data = o.data.copy()
        c.name = o.name + "_L1"
        bpy.context.scene.collection.objects.link(c)
        decimate(c, target1)
        extra.append(c)
    decimate(o, target)
    report.append((o.name, before, tris(o)))

for o in bpy.context.scene.objects:
    o.select_set(o.type == "MESH")
bpy.ops.export_scene.fbx(filepath=dst, use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="OFF", path_mode="STRIP", embed_textures=False,
                         use_mesh_modifiers=True, add_leaf_bones=False)
for name, a, b in report:
    print(f"Y2555-PROP {name}: {a} -> {b} Dreiecke")
