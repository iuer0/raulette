# =============================================================================
#  Raül — icona quadrada (p. ex. per a un servidor de Discord)       Blender 5.x
# -----------------------------------------------------------------------------
#  Ús (s'obre el .blend d'una animació ja generada):
#    flatpak run --env=ICONA_FRAME=48 --env=ICONA_NOM=pistola org.blender.Blender \
#        -b "$PWD/Raul_disparar.blend" -P "$PWD/render_icona.py"
#  Variables (opcionals): ICONA_FRAME, ICONA_NOM, ICONA_LENS (mm), ICONA_MIRA (on mira la càmera:
#  "cap", "cap_pistola", "cap_mans"), ICONA_MIDA (px, 1024).
#  Sortida: Animacions/icones/raul_<nom>.png (quadrat) i raul_<nom>_cercle.png (com el retalla Discord).
#  Il·luminació de l'escena del joc: làmpada penjada sobre la mesa (càlida), contorn vermell per darrere, fons negre.
#  No desa res al .blend.
#  ATENCIÓ: és la cara d'una persona real. No publicar la imatge sense el seu permís.
# =============================================================================

import bpy, os, math
from mathutils import Vector

E = os.environ
FRAME = int(E.get("ICONA_FRAME", 48))
NOM   = E.get("ICONA_NOM", "icona")
LENS  = float(E.get("ICONA_LENS", 70))
MIRA  = E.get("ICONA_MIRA", "cap_pistola")
MIDA  = int(E.get("ICONA_MIDA", 1024))
HERE  = os.path.dirname(bpy.data.filepath)
OUT   = os.path.join(HERE, "icones"); os.makedirs(OUT, exist_ok=True)

sc = bpy.context.scene
sc.frame_set(FRAME)
rig = bpy.data.objects["rig"]; pb = rig.pose.bones
W = rig.matrix_world

def head_pt():
    b = pb["ORG-spine.006"] if "ORG-spine.006" in pb else pb["head"]
    return W @ (b.head + (b.tail - b.head) * 0.45)
def hands_pt():
    return W @ ((pb["ORG-hand.L"].head + pb["ORG-hand.R"].head) * 0.5)

# ------------------------------------------------------------------ escena ---
for n in ("ANIM_Cadira", "ANIM_Terra"):
    o = bpy.data.objects.get(n)
    if o: o.hide_render = True
mesa = bpy.data.objects.get("ANIM_Mesa")
if mesa:
    m = bpy.data.materials.new("ICONA_Fusta"); m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (0.06, 0.035, 0.02, 1); bsdf.inputs["Roughness"].default_value = 0.55
    mesa.data.materials.clear(); mesa.data.materials.append(m)

world = sc.world or bpy.data.worlds.new("World"); sc.world = world
world.use_nodes = True
bg = world.node_tree.nodes.get("Background")
bg.inputs["Color"].default_value = (0.004, 0.004, 0.005, 1); bg.inputs["Strength"].default_value = 1.0

for o in [o for o in bpy.data.objects if o.type == 'LIGHT']: o.hide_render = True
def light(name, kind, loc, target, energy, color, size=0.3, spot=None):
    ld = bpy.data.lights.new(name, kind); ld.energy = energy; ld.color = color
    if kind == 'AREA': ld.size = size
    if kind == 'SPOT':
        ld.spot_size = math.radians(spot or 60); ld.spot_blend = 0.45; ld.shadow_soft_size = size
    ob = bpy.data.objects.new(name, ld); sc.collection.objects.link(ob)
    ob.location = loc; ob.rotation_euler = (target - loc).to_track_quat('-Z', 'Y').to_euler()
    return ob

cam0 = bpy.data.objects.get("ANIM_Cam_Jugador")
eye = cam0.matrix_world.translation.copy() if cam0 else head_pt() + Vector((0, -1.8, 0))
H = head_pt()
fwd = (eye - H); fwd.z = 0; fwd.normalize()            # del Raül cap al jugador
side = fwd.cross(Vector((0, 0, 1)))
lamp = H + fwd * 0.70 + Vector((0, 0, 0.50))           # làmpada penjada sobre la mesa, davant seu
light("ICONA_Lampada", 'SPOT', lamp, H - Vector((0, 0, 0.25)), 220, (1.0, 0.72, 0.45), size=0.12, spot=75)
light("ICONA_Contorn", 'AREA', H - fwd * 0.55 + side * 0.35 + Vector((0, 0, 0.35)), H, 60, (1.0, 0.12, 0.08), size=0.5)
light("ICONA_Omplir", 'AREA', eye + Vector((0, 0, 0.1)), H, 14, (0.55, 0.65, 1.0), size=1.0)

# ------------------------------------------------------------------ càmera ---
gun = bpy.data.objects.get("ANIM_Pistola")
if MIRA == "cap_pistola" and gun: tgt = H.lerp(gun.matrix_world.translation, 0.30) + Vector((0, 0, -0.03))
elif MIRA == "cap_mans": tgt = H.lerp(hands_pt(), 0.36)
else: tgt = H
cd = bpy.data.cameras.new("ICONA_Cam"); cd.lens = LENS; cd.clip_start = 0.02
cam = bpy.data.objects.new("ICONA_Cam", cd); sc.collection.objects.link(cam)
cam.location = eye; cam.rotation_euler = (tgt - eye).to_track_quat('-Z', 'Y').to_euler()
sc.camera = cam

# ------------------------------------------------------------------ render ---
r = sc.render
r.engine = 'BLENDER_EEVEE'
r.resolution_x = r.resolution_y = MIDA; r.resolution_percentage = 100
r.film_transparent = False
r.image_settings.file_format = 'PNG'
try:
    sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Punchy'
except Exception: pass
try:
    sc.eevee.taa_render_samples = 64
    sc.eevee.use_shadows = True
except Exception: pass
out = os.path.join(OUT, f"raul_{NOM}.png")
r.filepath = out
bpy.ops.render.render(write_still=True)

# Previsualització del retall circular de Discord (fora del cercle, el gris fosc de Discord).
import numpy as np
img = bpy.data.images.load(out)
w, h = img.size
a = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
yy, xx = np.mgrid[0:h, 0:w]
rr = np.hypot(xx - (w - 1) / 2, yy - (h - 1) / 2) / (w / 2)
edge = np.clip((1.0 - rr) * w / 2, 0, 1)[..., None]          # vora suau d'1 px
disc = np.array([0x31, 0x33, 0x38, 255], dtype=np.float32) / 255
a = a * edge + disc * (1 - edge)
o2 = bpy.data.images.new("cercle", w, h, alpha=True)
o2.pixels = a.ravel()
o2.filepath_raw = os.path.join(OUT, f"raul_{NOM}_cercle.png"); o2.file_format = 'PNG'; o2.save()
print("[Icona]", out)
