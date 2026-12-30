# Génère des rochers low-poly et un cairn pour l'Expédition Himalaya (Unity).
# Usage (sans interface) :
#   /Applications/Blender.app/Contents/MacOS/Blender -b -P Assets/_Project/Blender/genere_rochers.py -- Assets/_Project/Models/Expedition
# Chaque modèle tient dans un cube d'environ 1 m (mis à l'échelle dans Unity), facettes plates, < 800 triangles.
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector, noise

sortie = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "."
os.makedirs(sortie, exist_ok=True)


def vider_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)


def rocher_bmesh(bm, graine, centre=Vector((0, 0, 0)), taille=Vector((1, 1, 1)), subdiv=2):
    """Icosphère déformée par un bruit : rocher anguleux, base aplatie (posé au sol)."""
    random.seed(graine)
    decal = Vector((random.uniform(0, 100), random.uniform(0, 100), random.uniform(0, 100)))
    res = bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=0.5)
    for v in res["verts"]:
        d = v.co.normalized()
        b = noise.noise(d * 1.6 + decal) * 0.22 + noise.noise(d * 4.0 + decal) * 0.07
        v.co = d * (0.5 + b)
        v.co.z = max(v.co.z, -0.32)            # base plate
        v.co = Vector((v.co.x * taille.x, v.co.y * taille.y, v.co.z * taille.z)) + centre
    return res["verts"]


def exporter(nom, bm):
    me = bpy.data.meshes.new(nom)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = False                    # facettes plates : lecture claire sous lumière rasante
    obj = bpy.data.objects.new(nom, me)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    chemin = os.path.join(sortie, nom + ".fbx")
    bpy.ops.export_scene.fbx(filepath=chemin, use_selection=True, axis_forward="-Z", axis_up="Y",
                             apply_scale_options="FBX_SCALE_ALL", apply_unit_scale=True,
                             bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False)
    print("[Rochers] %s : %d triangles -> %s" % (nom, sum(len(p.vertices) - 2 for p in me.polygons), chemin))


vider_scene()
formes = [Vector((1.0, 0.8, 0.7)), Vector((1.0, 1.0, 0.55)), Vector((0.8, 1.0, 0.9)), Vector((1.0, 0.7, 1.0))]
for i, f in enumerate(formes):
    bm = bmesh.new()
    rocher_bmesh(bm, 11 + i * 7, taille=f, subdiv=3)
    exporter("Rocher_%d" % i, bm)

# Cairn : 5 pierres plates empilées, de plus en plus petites, légèrement décalées.
bm = bmesh.new()
z = 0.0
for k in range(5):
    s = 1.0 - k * 0.16
    h = 0.22 * s
    rocher_bmesh(bm, 101 + k, centre=Vector((math.sin(k * 2.1) * 0.04, math.cos(k * 1.7) * 0.04, z + h * 0.32)),
                 taille=Vector((0.55 * s, 0.48 * s, h)), subdiv=1)
    z += h * 0.78
exporter("Cairn", bm)
