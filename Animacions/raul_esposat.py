# =============================================================================
#  Raül — animació "Emmanillat" (Lacetania Backshot Rollet)       Blender 5.x
# -----------------------------------------------------------------------------
#  El jugador ha fet servir les esposes: el Raül, ASSEGUT, se les ha de posar
#  ell mateix i perd el torn.
#  Ús (sense finestra, camins absoluts):
#    flatpak run org.blender.Blender -b "$PWD/Raul_final.blend" -P "$PWD/raul_esposat.py"
#  o bé obre Raul_final.blend > Scripting > Open > aquest fitxer > Run Script.
#  Crea l'acció "Raul_Emmanillat" (30 fps), les esposes animades (objectes
#  ANIM_Esposa_*), previews a Animacions/previews/esposes/ i desa una còpia a
#  Animacions/Raul_esposat.blend (no toca Raul_final.blend).
#  És idempotent: esborra tot el que comença per "ANIM_" i l'acció abans de refer-ho.
#
#  Fases (frames a 30 fps):
#    1-16     les esposes arriben lliscant per la mesa (obertes)
#    16-52    les mira, mira el jugador sense creure-s'ho, nega amb el cap, sospira
#    52-62    la mà dreta agafa l'anella A; la mà esquerra s'aixeca i ofereix el canell
#    62-81    porta l'anella A al canell esquerre (l'anella B penja de la cadena)
#    81-87    la mandíbula es tanca: CLIC1 (marcador -> animation event a Unity)
#    87-104   deixa anar l'anella; la mà esquerra agafa l'anella B; el canell dret s'ofereix
#    104-121  porta l'anella B al canell dret
#    121-127  CLIC2
#    127-142  deixa anar i posa les mans emmanillades sobre la mesa
#    148      estirada de la cadena (TIRADA) i torna
#    153-185  mira el jugador, emprenyat (pose final: torn perdut)
# =============================================================================

import bpy, math, os, random
from mathutils import Vector, Matrix, Quaternion
from mathutils.kdtree import KDTree

# ---------------------------------------------------------------- ajustos ---
ACTION_NAME = "Raul_Emmanillat"
FPS         = 30
FRAME_END   = 185
SLIDE_END   = 16
GRAB_A, LIFT_A, PRE_A, ON_A, CLIC1, RELEASE_A = 62, 67, 75, 81, 87, 94
GRAB_B, LIFT_B, PRE_B, ON_B, CLIC2, RELEASE_B = 104, 109, 115, 121, 127, 134
REST, TUG, TUG_BACK = 142, 148, 153
RING_R      = 0.047       # radi interior de l'anella (m): el canell del model fa ~0.04
WRIST_BACK  = 0.040       # l'anella es posa tant per sobre del canell (avantbraç), per sobre la canellera
OPEN_DEG    = 115.0       # obertura de la mandíbula
OFFER_UP    = 0.060       # quant aixeca el canell per oferir-lo (perquè l'anella no toqui la mesa)
GRIP_GAP    = float(os.environ.get("ESPOSES_GAP", 0.022))   # palmell - cara de la carcassa (m)
GRIP_CURL   = float(os.environ.get("ESPOSES_CURL", 28))     # tancament dels dits en aguantar una anella
RENDER_PREVIEWS = os.environ.get("ESPOSES_PREVIEWS", "1") == "1"
PREVIEW_FRAMES  = [1, 10, 16, 30, 40, 52, 62, 70, 78, 84, 87, 96, 104, 112, 118, 124, 127, 136, 142, 148, 160, 185]

HERE = os.path.dirname(bpy.data.filepath) or os.path.expanduser("~")
CUFF_CANDIDATES = [
    os.path.join(HERE, "..", "LacetaniaBackshotRollet", "Modelos", "Modelos de objetos (habilidades)", "Esposas", "source", "Handcuffs.glb"),
    os.path.join(HERE, "..", "Modelos", "Modelos de objetos (habilidades)", "Esposas", "source", "Handcuffs.glb"),
    os.path.join(HERE, "..", "JuegoUnity", "Assets", "Juego", "Models", "Modelos de objetos (habilidades)", "Esposas", "source", "Handcuffs.glb"),
]
CUFFS_GLB = next((os.path.normpath(p) for p in CUFF_CANDIDATES if os.path.exists(p)), None)
PREVIEW_DIR = os.path.join(HERE, "previews", "esposes")
os.makedirs(PREVIEW_DIR, exist_ok=True)
LOG = []
def log(*a):
    s = " ".join(str(x) for x in a); LOG.append(s); print("[Esposes]", s)

scene = bpy.context.scene
rig   = bpy.data.objects["rig"]
pb    = rig.pose.bones
bones = rig.data.bones

if bpy.context.object and bpy.context.object.mode != 'OBJECT':
    bpy.ops.object.mode_set(mode='OBJECT')

# ------------------------------------------------------------- neteja ------
for ob in [o for o in bpy.data.objects if o.name.startswith("ANIM_")]:
    bpy.data.objects.remove(ob, do_unlink=True)
for act in [a for a in bpy.data.actions if a.name.startswith(ACTION_NAME) or a.name.startswith("ANIM_")]:
    bpy.data.actions.remove(act)
for m in [m for m in bpy.data.meshes if m.name.startswith("ANIM_") and m.users == 0]:
    bpy.data.meshes.remove(m)
if rig.animation_data:
    rig.animation_data.action = None
for b in pb:
    b.location = (0, 0, 0); b.scale = (1, 1, 1)
    b.rotation_quaternion = (1, 0, 0, 0); b.rotation_euler = (0, 0, 0)
scene.timeline_markers.clear()     # Raul_final.blend porta desat un "DISPAR" d'una altra animació

# FBX (i per tant Unity) no admet B-bones: amb ossos rectes, el que es veu aquí i les comprovacions de
# contacte (anelles - avantbraç) són el que es veurà al joc. Només afecta la còpia Raul_esposat.blend.
for b in rig.data.bones:
    if b.use_deform and b.bbone_segments > 1: b.bbone_segments = 1

scene.render.fps = FPS
scene.frame_start, scene.frame_end = 1, FRAME_END
scene.frame_set(1)
bpy.context.view_layer.update()

col = bpy.data.collections.get("ANIM_Ajudes") or bpy.data.collections.new("ANIM_Ajudes")
if col.name not in scene.collection.children:
    scene.collection.children.link(col)
col_cuffs = bpy.data.collections.get("ANIM_Esposes") or bpy.data.collections.new("ANIM_Esposes")
if col_cuffs.name not in scene.collection.children:
    scene.collection.children.link(col_cuffs)

# ------------------------------------------------------------ utilitats ----
def rest_head(n): return bones[n].head_local.copy()
def rest_tail(n): return bones[n].tail_local.copy()
def rest3(n):     return bones[n].matrix_local.to_3x3()

def basis(fwd, side, origin):
    """Matriu 4x4 a partir de dues direccions (fwd, side) i un origen."""
    f = fwd.normalized()
    s = (side - f * side.dot(f)).normalized()
    c = f.cross(s)
    M = Matrix((f, s, c)).transposed().to_4x4()
    M.translation = origin
    return M

def frame3(X, Y, Z, o):
    M = Matrix((X, Y, Z)).transposed().to_4x4(); M.translation = o; return M

def set_rot(bone, q):
    b = pb[bone]
    if b.rotation_mode == 'QUATERNION': b.rotation_quaternion = q
    elif b.rotation_mode == 'AXIS_ANGLE':
        ax, ang = q.to_axis_angle(); b.rotation_axis_angle = (ang, *ax)
    else: b.rotation_euler = q.to_euler(b.rotation_mode)

def key_rot(bone, f):
    b = pb[bone]
    path = {'QUATERNION': 'rotation_quaternion', 'AXIS_ANGLE': 'rotation_axis_angle'}.get(b.rotation_mode, 'rotation_euler')
    b.keyframe_insert(path, frame=f, group=bone)

def key_loc(bone, f): pb[bone].keyframe_insert("location", frame=f, group=bone)

def world_rot_local(bone, axis, deg):
    return Quaternion((rest3(bone).inverted() @ axis).normalized(), math.radians(deg))

def set_prop(bone, prop, val, f=1):
    if bone in pb and prop in pb[bone].keys():
        pb[bone][prop] = val
        pb[bone].keyframe_insert(f'["{prop}"]', frame=f, group=bone)
        return True
    log("AVÍS: no existeix", bone, prop); return False

last_q = {}
def set_matrix_and_key(bone, M, f, rotate=True):
    b = pb[bone]
    b.matrix = M
    if rotate and b.rotation_mode == 'QUATERNION':
        q = b.rotation_quaternion.copy()
        if bone in last_q and q.dot(last_q[bone]) < 0: q.negate(); b.rotation_quaternion = q
        last_q[bone] = q.copy()
    key_loc(bone, f)
    if rotate: key_rot(bone, f)

def smooth(t):
    t = max(0.0, min(1.0, t)); return t * t * (3 - 2 * t)

def lerp_M(M1, M2, t):
    q1, q2 = M1.to_quaternion(), M2.to_quaternion()
    if q1.dot(q2) < 0: q2.negate()
    M = q1.slerp(q2, t).to_matrix().to_4x4()
    M.translation = M1.translation.lerp(M2.translation, t)
    return M

def shift(M, v):
    M = M.copy(); M.translation += v; return M

# ------------------------------------------------------- mesures del rig ---
UP    = Vector((0, 0, 1))
LEFT  = (rest_head("ORG-hand.L") - rest_head("ORG-hand.R")); LEFT.z = 0; LEFT.normalize()
FWD   = LEFT.cross(UP).normalized()
RIGHT = -LEFT

hip_z    = rest_head("ORG-thigh.L").z
shin_len = (rest_tail("ORG-shin.L") - rest_head("ORG-shin.L")).length
ankle_z  = rest_head("ORG-foot.L").z
seat_hip_z = shin_len + ankle_z + 0.02
drop     = hip_z - seat_hip_z
hip_c    = (rest_head("ORG-thigh.L") + rest_head("ORG-thigh.R")) * 0.5
hip_c.z  = seat_hip_z
table_z  = seat_hip_z + 0.22
table_near = 0.22
table_depth = 1.30
eye_z    = rest_head("ORG-spine.006").z - drop + 0.08
player_eye = hip_c + FWD * (table_near + table_depth + 0.35); player_eye.z = eye_z
log(f"seat {seat_hip_z:.3f} drop {drop:.3f} table {table_z:.3f}")

def hand_rest_frame(side):
    w = rest_head(f"ORG-hand.{side}")
    fwd = rest_head(f"ORG-f_middle.01.{side}") - w
    thumb_side = rest_head(f"ORG-f_index.01.{side}") - rest_head(f"ORG-f_pinky.01.{side}")
    return basis(fwd, thumb_side, w), fwd.length

SEM_REST = {}; HAND_LEN = {}
for s in "LR":
    SEM_REST[s], HAND_LEN[s] = hand_rest_frame(s)
ORG_REST = {s: bones[f"ORG-hand.{s}"].matrix_local for s in "LR"}

def ctrl_from_sem(side, T_sem):
    return T_sem @ SEM_REST[side].inverted() @ bones[f"hand_ik.{side}"].matrix_local

def sem_eval(side):
    """Sistema semàntic de la mà (X dits, Y polze, Z = X x Y) segons l'os avaluat."""
    return pb[f"ORG-hand.{side}"].matrix @ ORG_REST[side].inverted() @ SEM_REST[side]

def ev(f):
    scene.frame_set(f); rig.update_tag(); bpy.context.view_layer.update()

# ---------------------------------------------------------- props del rig --
for s in "LR":
    set_prop(f"upper_arm_parent.{s}", "IK_FK", 0.0)
    set_prop(f"upper_arm_parent.{s}", "IK_Stretch", 0.0)
    set_prop(f"upper_arm_parent.{s}", "pole_vector", 1)
    set_prop(f"thigh_parent.{s}", "IK_FK", 1.0)

# ------------------------------------------------------- PAS 1: cos --------
torso_loc = rest3("torso").inverted() @ Vector((0, 0, -drop))
pb["torso"].location = torso_loc; key_loc("torso", 1)

def thigh_angle(side):
    d = rest_tail(f"ORG-thigh.{side}") - rest_head(f"ORG-thigh.{side}")
    for sgn in (1, -1):
        v = Quaternion(LEFT, math.radians(85 * sgn)) @ d
        if v.dot(FWD) > 0: return 85 * sgn
    return 85
for s in "LR":
    a = thigh_angle(s)
    splay = 6 if s == "L" else -6
    set_rot(f"thigh_fk.{s}", world_rot_local(f"thigh_fk.{s}", LEFT, a) @ world_rot_local(f"thigh_fk.{s}", UP, splay))
    key_rot(f"thigh_fk.{s}", 1)
    set_rot(f"shin_fk.{s}", world_rot_local(f"shin_fk.{s}", LEFT, -0.88 * a)); key_rot(f"shin_fk.{s}", 1)
    set_rot(f"foot_fk.{s}", world_rot_local(f"foot_fk.{s}", LEFT, -0.1 * a)); key_rot(f"foot_fk.{s}", 1)

# Pit: inclinació endavant (+) i gir cap a l'esquerra (+), en graus.
CHEST = {1: (0, 0), 14: (3, 0), 30: (4, 0), 38: (0, 0), 46: (-4, 0), 54: (2, 0),
         62: (8, -5), 72: (8, 0), 84: (9, 4), 94: (8, 3), 104: (9, 4), 115: (9, 0), 127: (9, -2),
         136: (6, 0), 142: (5, 0), 148: (7, 0), 153: (4, 0), 162: (-1, 0), 185: (-2, 0)}
# Cap: mirar avall (+) i girar a l'esquerra (+).
HEAD  = {1: (4, 0), 8: (12, 0), 16: (22, 0), 28: (22, 0), 34: (-3, 0), 39: (-3, 0),
         42: (-2, 9), 45: (-2, -9), 48: (-2, 7), 52: (2, 0), 58: (20, -9), 66: (18, -4),
         76: (22, 6), 87: (24, 6), 92: (16, 2), 100: (22, 6), 110: (20, -2), 121: (24, -6),
         127: (24, -6), 134: (18, 0), 142: (14, 0), 148: (20, 0), 154: (8, 0), 160: (-4, 0),
         170: (-5, 4), 185: (-4, 3)}
for f, (lean, yaw) in CHEST.items():
    set_rot("chest", world_rot_local("chest", LEFT, lean) @ world_rot_local("chest", UP, yaw)); key_rot("chest", f)
for f, (pitch, yaw) in HEAD.items():
    set_rot("head", world_rot_local("head", LEFT, pitch) @ world_rot_local("head", UP, yaw)); key_rot("head", f)
# respiració + sospir (puja i baixa el tors entre 40 i 56) + bufada final
SIGH = {38: 0.0, 44: 0.016, 52: -0.012, 58: 0.0, 156: 0.0, 160: 0.010, 168: -0.008, 174: 0.0}
def sigh_off(f):
    ks = sorted(SIGH)
    for a_, b_ in zip(ks, ks[1:]):
        if a_ <= f <= b_: return SIGH[a_] + (SIGH[b_] - SIGH[a_]) * smooth((f - a_) / (b_ - a_))
    return 0.0
for f in sorted(set(range(1, FRAME_END + 1, 12)) | set(SIGH)):
    br = 0.006 * math.sin(f / FPS * 2 * math.pi * 0.45) + sigh_off(f)
    pb["torso"].location = torso_loc + rest3("torso").inverted() @ Vector((0, 0, br)); key_loc("torso", f)

rig.animation_data.action.name = ACTION_NAME

# ----------------------------------------------------------- les esposes ---
def import_cuffs():
    if not CUFFS_GLB: raise RuntimeError("No trobo Handcuffs.glb: " + str(CUFF_CANDIDATES))
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=CUFFS_GLB)
    new = [o for o in bpy.data.objects if o not in before]
    mesh = [o for o in new if o.type == 'MESH'][0]
    mw = mesh.matrix_world.copy(); mesh.parent = None
    mesh.data.transform(mw); mesh.matrix_world = Matrix.Identity(4)
    for o in new:
        if o is not mesh: bpy.data.objects.remove(o, do_unlink=True)
    for c in mesh.users_collection: c.objects.unlink(mesh)
    col_cuffs.objects.link(mesh)
    before = set(bpy.data.objects)
    for o in bpy.context.selected_objects: o.select_set(False)
    bpy.context.view_layer.objects.active = mesh; mesh.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.separate(type='LOOSE')
    bpy.ops.object.mode_set(mode='OBJECT')
    for o in bpy.context.selected_objects: o.select_set(False)
    return [mesh] + [o for o in bpy.data.objects if o not in before]

def join(objs, name):
    with bpy.context.temp_override(active_object=objs[0], object=objs[0],
                                   selected_objects=objs, selected_editable_objects=objs):
        bpy.ops.object.join()
    o = objs[0]; o.name = name; o.data.name = name
    return o

def centroid(o): return sum((v.co for v in o.data.vertices), Vector()) / len(o.data.vertices)

parts = import_cuffs()
links = [p for p in parts if len(p.data.vertices) == 153]
if len(links) != 5: log("AVÍS: esperava 5 baules i n'he trobat", len(links))
links.sort(key=lambda o: centroid(o).x)
mid_x = sum(centroid(o).x for o in links) / len(links)
rest_parts = [p for p in parts if p not in links]
JAW_N = (148, 124, 85, 56)        # peces de la mandíbula (arc que gira) de cada anella
PIN_N = 79                        # passador (eix de la mandíbula)
link_pts = [v.co.copy() for o in links for v in o.data.vertices]

CUFF = []                         # info de cada anella (0 = esquerra del model, 1 = dreta)
for k in (0, 1):
    mine = [p for p in rest_parts if (centroid(p).x < mid_x) == (k == 0)]
    jaw_p = [p for p in mine if len(p.data.vertices) in JAW_N]
    pin_p = [p for p in mine if len(p.data.vertices) == PIN_N]
    frm_p = [p for p in mine if p not in jaw_p]
    log(f"anella {k}: {len(frm_p)} peces de marc, {len(jaw_p)} de mandíbula, {len(pin_p)} passador")
    pts_ring = [v.co.copy() for p in mine for v in p.data.vertices]
    y_mid = sum(p.y for p in pts_ring) / len(pts_ring)
    # centre de l'anella: el punt del pla XZ més lluny de qualsevol vèrtex (el forat)
    kd = KDTree(len(pts_ring))
    for i, p in enumerate(pts_ring): kd.insert(Vector((p.x, 0, p.z)), i)
    kd.balance()
    xs = [p.x for p in pts_ring]; zs = [p.z for p in pts_ring]
    def enclosed(q, R):
        """El punt és dins del forat: hi ha vèrtexs de l'anella en els 12 sectors al voltant."""
        sect = set()
        for co, _, d in kd.find_range(q, R):
            if d > 1e-6: sect.add(int((math.atan2(co.z - q.z, co.x - q.x) + math.pi) / (2 * math.pi) * 12) % 12)
        return len(sect) == 12
    span = max(max(xs) - min(xs), max(zs) - min(zs))
    best = (0, None)
    nx, nz = 90, 90
    for i in range(nx):
        for j in range(nz):
            q = Vector((min(xs) + (max(xs) - min(xs)) * i / (nx - 1), 0, min(zs) + (max(zs) - min(zs)) * j / (nz - 1)))
            d = kd.find(q)[2]
            if d > best[0] and enclosed(q, 0.6 * span): best = (d, q)
    r_in, c2 = best
    center = Vector((c2.x, y_mid, c2.z))
    anchor = min(link_pts, key=lambda p: p.x) if k == 0 else max(link_pts, key=lambda p: p.x)
    Z = Vector((0, 1, 0))
    Y = anchor - center; Y.y = 0; Y.normalize()
    X = Y.cross(Z)
    M = frame3(X, Y, Z, center)
    Mi = M.inverted()
    jaw_pts = [Mi @ v.co for p in jaw_p for v in p.data.vertices]
    frm_pts = [Mi @ v.co for p in frm_p for v in p.data.vertices]
    jc = sum(jaw_pts, Vector()) / len(jaw_pts)
    gap = Vector((jc.x, jc.y, 0)).normalized()
    # radi exterior: la mandíbula en la direcció de l'obertura (la cua entra dins la carcassa)
    sector = [Vector((p.x, p.y, 0)).length for p in jaw_pts if Vector((p.x, p.y, 0)).normalized().dot(gap) > 0.85]
    r_out = max(sector) if sector else r_in * 1.3
    house = [p for p in frm_pts if p.y > r_in * 1.05]
    H = sum(house, Vector()) / len(house) if house else Vector((0, r_in * 1.4, 0))
    half_th = max(abs(p.z) for p in frm_pts)
    pivot = (Mi @ centroid(pin_p[0])) if pin_p else Vector()
    pivot.z = 0
    # sentit d'obertura: la mandíbula surt cap enfora de l'anella
    def jaw_dist(sgn):
        R = Matrix.Rotation(math.radians(sgn * OPEN_DEG), 3, 'Z')
        q = sum(((R @ (p - pivot)) + pivot for p in jaw_pts), Vector()) / len(jaw_pts)
        return Vector((q.x, q.y, 0)).length
    open_sign = 1 if jaw_dist(1) > jaw_dist(-1) else -1
    CUFF.append(dict(M=M, frm=frm_p, jaw=jaw_p, r_in=r_in, r_out=r_out, gap=gap, H=H, half_th=half_th,
                     pivot=pivot, anchor=Mi @ anchor, open_sign=open_sign))
    log(f"  r_in {r_in:.3f} r_out {r_out:.3f} (model) gap {tuple(round(v,2) for v in gap)} "
        f"àncora {tuple(round(v,3) for v in Mi @ anchor)} obre {open_sign:+d}")

S = RING_R / CUFF[0]["r_in"]
# longitud de la cadena: àncora -> centres de les baules -> àncora
chain_pts = [CUFF[0]["M"] @ CUFF[0]["anchor"]] + [centroid(o) for o in links] + [CUFF[1]["M"] @ CUFF[1]["anchor"]]
CHAIN_LEN = sum((b - a).length for a, b in zip(chain_pts, chain_pts[1:])) * S
log(f"escala {S:.3f}: radi interior {RING_R*100:.1f} cm, exterior {CUFF[0]['r_out']*S*100:.1f} cm, "
    f"cadena {CHAIN_LEN*100:.1f} cm, total {0.545*S*100:.0f} cm")

for k, c in enumerate(CUFF):
    for key in ("r_in", "r_out", "half_th"): c[key] *= S
    for key in ("H", "pivot", "anchor"): c[key] = c[key] * S
    Mi = Matrix.Scale(S, 4) @ c["M"].inverted()
    frm = join(c["frm"], f"ANIM_Esposa_{'AB'[k]}")
    frm.data.transform(Mi)
    jaw = join(c["jaw"], f"ANIM_Esposa_{'AB'[k]}_Mandibula")
    jaw.data.transform(Matrix.Translation(-c["pivot"]) @ Mi)
    jaw.parent = frm; jaw.matrix_parent_inverse = Matrix.Identity(4)
    jaw.location = c["pivot"]; jaw.rotation_mode = 'XYZ'
    frm.rotation_mode = 'QUATERNION'
    c["obj"], c["jaw_obj"] = frm, jaw
LINK = []
for i, o in enumerate(links):
    pts = [v.co.copy() for v in o.data.vertices]
    cen = sum(pts, Vector()) / len(pts)
    a = max(pts, key=lambda p: (p - cen).length); b = max(pts, key=lambda p: (p - a).length)
    Yl = (b - a).normalized()
    Xl = max(pts, key=lambda p: ((p - cen) - Yl * (p - cen).dot(Yl)).length) - cen
    Xl = (Xl - Yl * Xl.dot(Yl)).normalized()
    Ml = frame3(Xl, Yl, Xl.cross(Yl), cen)
    o.data.transform(Matrix.Scale(S, 4) @ Ml.inverted())
    o.name = o.data.name = f"ANIM_Esposa_Baula{i+1}"
    o.rotation_mode = 'QUATERNION'
    LINK.append(o)
link_half_th = max(abs(v.co.z) for v in LINK[0].data.vertices)

def anchor_w(k, C): return C @ CUFF[k]["anchor"]

# ----------------------------------------- poses de les esposes a la mesa ---
A, B = 0, 1                       # A: canell esquerre (l'agafa la mà dreta) · B: canell dret
def lying(k, toward, pos):
    """Anella estirada a la mesa (eix de l'anella amunt), amb l'àncora cap a `toward`."""
    Y = toward.normalized(); Z = UP.copy(); X = Y.cross(Z)
    P = pos.copy(); P.z = table_z + CUFF[k]["half_th"] + 0.001
    return frame3(X, Y, Z, P)
M_table = hip_c + FWD * 0.40
gapAB = 0.80 * CHAIN_LEN
C_table = {A: lying(A, LEFT,  M_table + RIGHT * (gapAB / 2 + CUFF[A]["anchor"].y)),
           B: lying(B, RIGHT, M_table + LEFT  * (gapAB / 2 + CUFF[B]["anchor"].y))}

def slide(k, f):
    """Les esposes arriben lliscant des del costat del jugador i giren una mica."""
    t = 1 - (1 - min(1.0, (f - 1) / (SLIDE_END - 1))) ** 3
    R = Matrix.Rotation(math.radians(14 * (1 - t)), 4, UP)
    C = C_table[k].copy()
    C = Matrix.Translation(M_table) @ R @ Matrix.Translation(-M_table) @ C
    C.translation += FWD * 0.55 * (1 - t)
    return C

# ------------------------------------------------------------- dits --------
FINGERS = ["thumb", "f_index", "f_middle", "f_ring", "f_pinky"]
def curl_sign(chain):
    side = chain[-1]
    name2 = chain.replace(".01.", ".02.")
    palm = -SEM_REST[side].col[2].to_3d() if side == "R" else SEM_REST[side].col[2].to_3d()
    return 1 if rest3(name2).col[2].dot(palm) > 0 else -1
SIGN = {}
for s_ in "LR":
    for fn in FINGERS:
        n = f"{fn}.01.{s_}"
        if n in pb and n.replace(".01.", ".02.") in pb:
            SIGN[(fn, s_)] = curl_sign(n)

def set_fingers(s, curl, index=None, thumb=None, key_frame=None):
    for fn in FINGERS:
        if (fn, s) not in SIGN: continue
        c = curl
        if fn == "f_index" and index is not None: c = index
        if fn == "thumb": c = thumb if thumb is not None else curl * 0.4
        for j, k in ((".01.", 0.8), (".02.", 1.0), (".03.", 0.7)):
            n = f"{fn}{j}{s}"
            if n not in pb: continue
            set_rot(n, Quaternion(Vector((1, 0, 0)), math.radians(SIGN[(fn, s)] * c * k)))
            if key_frame is not None: key_rot(n, key_frame)

# --------------------------------------------- agafada: anella a la mà ------
def make_K(k, side):
    """Anella k en l'espai semàntic de la mà: la carcassa entre el polze i els dits, l'anella
    sortint per davant dels dits i el seu eix perpendicular al palmell."""
    c = CUFF[k]; hl = HAND_LEN[side]
    palm = Vector((0, 0, -1)) if side == "R" else Vector((0, 0, 1))
    Yc = Vector((-1, 0, 0)); Zc = -palm; Xc = Yc.cross(Zc)
    R = Matrix((Xc, Yc, Zc)).transposed()
    h = Vector((0.85 * hl, 0.0, 0)) + palm * (c["half_th"] + GRIP_GAP)
    M = R.to_4x4(); M.translation = h - R @ c["H"]
    return M
K = {(A, "R"): make_K(A, "R"), (B, "L"): make_K(B, "L")}

def pole_pos(S_, W, side):
    out = RIGHT if side == "R" else LEFT
    return (S_ + W) * 0.5 + out * 0.25 - UP * 0.30 - FWD * 0.10

def key_hand(side, f, T_sem):
    ev(f)
    set_matrix_and_key(f"hand_ik.{side}", ctrl_from_sem(side, T_sem), f)
    S_ = pb[f"ORG-upper_arm.{side}"].head.copy()
    pole = Matrix.Translation(pole_pos(S_, T_sem.translation, side)) @ rest3(f"upper_arm_ik_target.{side}").to_4x4()
    set_matrix_and_key(f"upper_arm_ik_target.{side}", pole, f, rotate=False)

# ------------------------------------------------ poses de les mans -------
ev(1)
SL = pb["ORG-upper_arm.L"].head.copy(); SR = pb["ORG-upper_arm.R"].head.copy()
def table_hand(side, S_, inward=0.05, fwd=0.30, up=0.025, tilt=0.0):
    inn = RIGHT if side == "L" else LEFT
    W = Vector((S_.x, S_.y, 0)) + FWD * fwd + inn * inward; W.z = table_z + up
    f = FWD * 0.85 + inn * 0.5 - UP * tilt
    return basis(f, inn, W)
TL = table_hand("L", SL); TR = table_hand("R", SR)
def hand_at(side, lateral, fwd, up, tilt=0.0, inward_f=0.5):
    """Mà amb el canell a `lateral` m del centre del cos (cap al seu costat), palmell avall."""
    out = LEFT if side == "L" else RIGHT
    W = hip_c + FWD * fwd + out * lateral; W.z = table_z + up
    return basis(FWD * 0.85 - out * inward_f - UP * tilt, -out, W)
# Separació dels canells: les àncores apunten l'una cap a l'altra, i entre elles hi ha d'haver
# una mica menys que la cadena (WRIST_BACK enrere el canell queda una mica més obert).
LAT = 0.5 * (CUFF[A]["anchor"].length + CUFF[B]["anchor"].length) * 0.70 + 0.33 * CHAIN_LEN
log(f"canells a ±{LAT*100:.1f} cm del centre")
# canell ofert: aixecat i cap al centre (els dos canells han de quedar a l'abast de la cadena)
TLo = hand_at("L", LAT, 0.50, 0.025 + OFFER_UP, tilt=0.15)
TRo = hand_at("R", LAT, 0.50, 0.025 + OFFER_UP, tilt=0.15)

def wrist_cuff(side, k, f):
    """Pose de l'anella k tancada al voltant de l'avantbraç `side` (frame f): eix de l'anella al llarg
    de l'avantbraç, àncora cap a l'altre canell (la cadena no s'estira) i, dels dos sentits possibles,
    el que deixa l'obertura (mandíbula) més cap avall: l'anella entra al canell des de dalt."""
    ev(f)
    fa = pb[f"ORG-forearm.{side}"]
    d = (fa.tail - fa.head).normalized()
    P = fa.tail - d * WRIST_BACK
    other = (RIGHT if side == "L" else LEFT) * 0.9 + UP * 0.25
    c = CUFF[k]; gl = c["gap"]
    best = None
    for zs in (1, -1):
        Zw = d * zs
        Yw = other - Zw * other.dot(Zw); Yw.normalize()
        Xw = Yw.cross(Zw)
        M = frame3(Xw, Yw, Zw, P)
        score = (M.to_3x3() @ gl).dot(-UP)
        if best is None or score > best[0]: best = (score, M)
    return best[1]

# Mà esquerra: repòs -> ofereix el canell -> (anella A) -> agafa B -> repòs emmanillat.
for f, T in {1: TL, 50: TL, 60: TLo, 75: TLo, 81: shift(TLo, -UP * 0.006), 87: shift(TLo, UP * 0.008),
             90: TLo, 94: TLo}.items():
    key_hand("L", f, T)
TA_on  = wrist_cuff("L", A, ON_A)
def gap_w(k, C): return (C.to_3x3() @ CUFF[k]["gap"]).normalized()
TA_pre = shift(TA_on, -gap_w(A, TA_on) * 0.075)
log("anella A al canell esquerre: àncora a", tuple(round(v, 3) for v in anchor_w(A, TA_on)))

# Mà dreta: repòs -> agafa A de la mesa -> la porta al canell esquerre -> deixa anar -> ofereix el canell.
KA_inv = K[(A, "R")].inverted()
CA_lift = shift(lerp_M(C_table[A], TA_pre, 0.35), UP * 0.05)
CA_path = {GRAB_A: C_table[A], LIFT_A: CA_lift, PRE_A: TA_pre, ON_A: TA_on, CLIC1: TA_on, CLIC1 + 3: TA_on}
T_grabA = C_table[A] @ KA_inv
fwd_of = lambda T: T.col[0].to_3d().normalized()
keysR = {1: TR, 50: TR, GRAB_A - 5: shift(T_grabA, UP * 0.06 - fwd_of(T_grabA) * 0.03)}
keysR.update({f: C @ KA_inv for f, C in CA_path.items()})
T_relA = TA_on @ KA_inv
keysR[RELEASE_A] = shift(T_relA, -fwd_of(T_relA) * 0.05 + UP * 0.04 + RIGHT * 0.03)
for f in sorted(keysR): key_hand("R", f, keysR[f])
# Anella A al canell esquerre: a partir del CLIC1 segueix l'avantbraç (relació presa de la mà que l'aguanta).
ev(CLIC1); WA = pb["ORG-forearm.L"].matrix.inverted() @ (sem_eval("R") @ K[(A, "R")])

KB = K[(B, "L")]; KB_inv = KB.inverted()
WLo = TLo.translation
REST_UP = CUFF[A]["r_out"] + 0.012
ST = {}                            # resultat del pas 2 (TB_on, WB...)

def anchor_dist(f):
    """Distància entre les dues àncores de la cadena al frame f (pas 2 i repòs)."""
    ev(f)
    a_ = anchor_w(A, pb["ORG-forearm.L"].matrix @ WA)
    Cb = (sem_eval("L") @ KB) if f < CLIC2 else (pb["ORG-forearm.R"].matrix @ ST["WB"])
    return (a_ - anchor_w(B, Cb)).length

def grab_pose(dr, df):
    """La mà esquerra agafa l'anella B (que penja de la cadena): els dits cap al centre, el palmell avall."""
    return basis(FWD * 0.55 + RIGHT * 0.80 - UP * 0.25, RIGHT * 0.5 - FWD * 0.6,
                 WLo + RIGHT * (0.02 + dr) + FWD * (0.01 + df))

def build_step2(lat_r, grab):
    """Pas 2: el canell dret s'ofereix a `lat_r` del centre i la mà esquerra hi porta l'anella B."""
    TRo_ = hand_at("R", lat_r, 0.50, 0.025 + OFFER_UP, tilt=0.15)
    for f in (GRAB_B, CLIC2 + 3, RELEASE_B): key_hand("R", f, TRo_)
    TB_on = wrist_cuff("R", B, ON_B)
    TB_pre = shift(TB_on, -gap_w(B, TB_on) * 0.075)
    CB_grab = grab @ KB
    CB_lift = shift(lerp_M(CB_grab, TB_pre, 0.35), UP * 0.03)
    CB_path = {GRAB_B: CB_grab, LIFT_B: CB_lift, PRE_B: TB_pre, ON_B: TB_on, CLIC2: TB_on, CLIC2 + 3: TB_on}
    keysL = {GRAB_B - 6: shift(grab, -fwd_of(grab) * 0.04 + UP * 0.02)}
    keysL.update({f: C @ KB_inv for f, C in CB_path.items()})
    # en deixar-la anar, la mà ja comença a anar cap al repòs (no s'allunya de l'altre canell)
    T_relB = shift(TB_on @ KB_inv, UP * 0.03)
    keysL[RELEASE_B] = lerp_M(T_relB, ST.get("TLr", T_relB), 0.35)
    for f in sorted(keysL): key_hand("L", f, keysL[f])
    ev(CLIC2); ST["WB"] = pb["ORG-forearm.R"].matrix.inverted() @ (sem_eval("L") @ KB)
    ST.update(TB_on=TB_on, TRo=TRo_)

def build_rest(lat, tug):
    """Repòs emmanillat: canells junts sobre la mesa, prou alts perquè les anelles no la travessin."""
    TLr = hand_at("L", lat, 0.46, REST_UP, tilt=0.35)
    TRr = hand_at("R", lat, 0.46, REST_UP, tilt=0.35)
    for f, (tl, tr) in {REST: (TLr, TRr), TUG: (shift(TLr, LEFT * tug + UP * 0.01), shift(TRr, RIGHT * tug + UP * 0.01)),
                        TUG_BACK: (TLr, TRr), 170: (shift(TLr, UP * 0.004), shift(TRr, UP * 0.004)),
                        FRAME_END: (TLr, TRr)}.items():
        key_hand("L", f, tl); key_hand("R", f, tr)
    ST.update(TLr=TLr, TRr=TRr)

# Es busquen les posicions on la cadena no s'estira: la mà esquerra agafa B a prop de l'àncora d'A,
# el canell dret s'acosta fins que la cadena hi arriba, i en repòs la cadena queda fluixa (SLACK).
SLACK = 0.82
lat_r, lat_rest, grab_off = LAT, LAT, (0.0, 0.0)
build_rest(lat_rest, 0.0)
GRAB_W = list(range(GRAB_B, LIFT_B + 1))          # l'agafada de B (la mà esquerra, a prop de la seva anella)
STEP2 = list(range(LIFT_B, REST + 1, 2))          # portar-la al canell dret, tancar-la i deixar-la
def ring_bottom(k, C):
    Z = C.col[2].to_3d().normalized()
    return C.translation.z - CUFF[k]["r_out"] * math.sqrt(max(0, 1 - Z.z ** 2)) - CUFF[k]["half_th"] * abs(Z.z) - table_z
# 1) agafada de B: el desplaçament de la mà que deixa la cadena fluixa sense que l'anella toqui la mesa
best = None
for dr in (-0.12, -0.09, -0.06, -0.03, 0.0, 0.03):
    for df in (-0.03, 0.0, 0.03, 0.06, 0.09):
        for du in (0.0, 0.03):
            g_ = shift(grab_pose(dr, df), UP * du)
            key_hand("L", GRAB_B, g_)
            d = anchor_dist(GRAB_B) / CHAIN_LEN
            low = ring_bottom(B, sem_eval("L") @ KB)
            cost = max(0.0, d - 0.85) * 4 + max(0.0, 0.005 - low) * 50 + 0.1 * (abs(dr) + abs(df) + du)
            if best is None or cost < best[0]: best = (cost, (dr, df, du), d, low)
grab_off = best[1]
grab_of = lambda: shift(grab_pose(grab_off[0], grab_off[1]), UP * grab_off[2])
log(f"agafada de B: desplaçament {grab_off} -> cadena {best[2]:.2f}, anella a {best[3]*100:.1f} cm de la mesa")
# 2) canell dret i repòs
for it in range(8):
    build_step2(lat_r, grab_of())
    worst_g = max(anchor_dist(f) for f in GRAB_W) / CHAIN_LEN
    worst = max(anchor_dist(f) for f in STEP2) / CHAIN_LEN
    d_rest = anchor_dist(REST) / CHAIN_LEN
    log(f"  iteració {it}: canell dret a {lat_r*100:.1f} cm, cadena màx agafant {worst_g:.2f} / portant {worst:.2f}, "
        f"repòs {d_rest:.2f} (repòs a {lat_rest*100:.1f} cm)")
    done = worst <= 1.02 and abs(d_rest - SLACK) < 0.04
    if worst > 1.02: lat_r = max(0.07, lat_r - 0.012)
    if abs(d_rest - SLACK) >= 0.04:
        lat_rest = max(0.07, lat_rest - 0.5 * (d_rest - SLACK) * CHAIN_LEN)
        build_rest(lat_rest, 0.0)
    if done: break
# estirada: la cadena ha de quedar just tibant (98 %)
tug = max(0.0, 0.5 * (0.98 - d_rest) * CHAIN_LEN)
build_rest(lat_rest, tug)
build_step2(lat_r, grab_of())
log(f"canell dret ofert a ±{lat_r*100:.1f} cm, repòs a ±{lat_rest*100:.1f} cm, estirada {tug*100:.1f} cm per mà, "
    f"cadena a l'estirada {anchor_dist(TUG) / CHAIN_LEN:.2f}")
TB_on, WB = ST["TB_on"], ST["WB"]
log("anella B al canell dret: àncora a", tuple(round(v, 3) for v in anchor_w(B, TB_on)))

# Dits
GRIP = (GRIP_CURL, GRIP_CURL * 0.9, GRIP_CURL * 0.65)
FING_R = {1: (12, 12, 5), 50: (12, 12, 5), GRAB_A - 5: (0, 0, 0), GRAB_A: GRIP,
          CLIC1 + 3: GRIP, RELEASE_A: (5, 5, 0), GRAB_B: (25, 20, 10),
          ON_B: (35, 30, 10), CLIC2: (60, 55, 20), CLIC2 + 4: (20, 18, 8), REST: (25, 22, 8),
          TUG: (55, 50, 25), TUG_BACK + 4: (25, 22, 8), FRAME_END: (28, 25, 10)}
FING_L = {1: (12, 12, 5), 50: (12, 12, 5), 60: (10, 10, 5), ON_A: (20, 18, 8), CLIC1: (55, 50, 20),
          CLIC1 + 4: (25, 22, 8), GRAB_B - 6: (0, 0, 0), GRAB_B: GRIP, CLIC2 + 3: GRIP,
          RELEASE_B: (5, 5, 0), REST: (25, 22, 8), TUG: (55, 50, 25), TUG_BACK + 4: (25, 22, 8),
          FRAME_END: (28, 25, 10)}
for side, table in (("R", FING_R), ("L", FING_L)):
    for f, fing in table.items(): set_fingers(side, *fing, key_frame=f)

# ------------------------------------------ PAS 4: coure les esposes -------
def C_held(k, side, f):
    ev(f); return sem_eval(side) @ K[(k, side)]

def C_A(f):
    if f <= SLIDE_END: return slide(A, f)
    if f < GRAB_A: return C_table[A]
    if f < CLIC1: return C_held(A, "R", f)
    ev(f); return pb["ORG-forearm.L"].matrix @ WA

BLEND_B = 6
def simulate_B():
    """L'anella B lliure (de SLIDE_END a GRAB_B): estirada per la cadena, amb gravetat i la mesa."""
    c = CUFF[B]; aB = c["anchor"].length
    C0 = C_table[B]
    Cc = C0.translation.copy(); An = anchor_w(B, C0)
    Cp, Ap = Cc.copy(), An.copy()
    Zp = C0.col[2].to_3d()
    g = Vector((0, 0, -9.8)); sub = 8; dt = 1.0 / FPS / sub
    out = {}
    for f in range(SLIDE_END + 1, GRAB_B + 1):
        A0 = anchor_w(A, C_A(f))
        for _ in range(sub):
            for cur, prv in ((Cc, Cp), (An, Ap)):
                v = (cur - prv) * 0.96
                prv[:] = cur
                cur += v + g * dt * dt
            for _ in range(6):
                d = An - A0
                if d.length > CHAIN_LEN: An[:] = A0 + d.normalized() * CHAIN_LEN
                e = An - Cc; L_ = e.length
                if L_ > 1e-6:
                    corr = e * ((L_ - aB) / L_) * 0.5
                    Cc += corr; An -= corr
                Y = (An - Cc).normalized()
                Z = Zp - Y * Zp.dot(Y)
                if Z.length > 1e-4: Zp = Z.normalized()
                floor_c = table_z + c["half_th"] + c["r_out"] * math.sqrt(max(0.0, 1 - Zp.z ** 2)) * 0.9
                floor_a = table_z + c["half_th"]
                for p, fl, prv in ((Cc, floor_c, Cp), (An, floor_a, Ap)):
                    if p.z < fl:
                        p.z = fl
                        prv.x += (p.x - prv.x) * 0.5; prv.y += (p.y - prv.y) * 0.5   # fregament
        Y = (An - Cc).normalized(); X = Y.cross(Zp).normalized()
        Zq = X.cross(Y)
        out[f] = frame3(X, Y, Zq, Cc.copy())
    return out
SIM_B = simulate_B()

def C_B(f):
    if f <= SLIDE_END: return slide(B, f)
    if f < GRAB_B - BLEND_B: return SIM_B[f]
    if f < GRAB_B:
        return lerp_M(SIM_B[f], C_held(B, "L", f), smooth((f - (GRAB_B - BLEND_B)) / BLEND_B))
    if f < CLIC2: return C_held(B, "L", f)
    ev(f); return pb["ORG-forearm.R"].matrix @ WB

def jaw_angle(f, on, clic):
    if f <= on: return OPEN_DEG
    if f >= clic: return 0.0
    t = (f - on) / (clic - on)
    return OPEN_DEG * (1 - t * t)

def chain_frames(P0, P1):
    """Matrius de les baules entre les dues àncores: corba amb fletxa (paràbola) i que no travessa la mesa."""
    d = (P1 - P0).length
    h = math.sqrt(max(0.0, 3 * d * (CHAIN_LEN - d) / 8)) if d < CHAIN_LEN else 0.0
    N = 40
    pts = []
    for i in range(N + 1):
        t = i / N
        p = P0.lerp(P1, t) - UP * 4 * h * t * (1 - t)
        p.z = max(p.z, table_z + link_half_th + 0.001)
        pts.append(p)
    cum = [0.0]
    for a_, b_ in zip(pts, pts[1:]): cum.append(cum[-1] + (b_ - a_).length)
    out = []
    n = len(LINK)
    for i in range(n):
        s_ = cum[-1] * (i + 0.5) / n
        j = max(1, next((j for j, c in enumerate(cum) if c >= s_), N))
        t = (s_ - cum[j - 1]) / max(1e-9, cum[j] - cum[j - 1])
        p = pts[j - 1].lerp(pts[j], t)
        Y = (pts[j] - pts[j - 1]).normalized()
        ref = UP if abs(Y.dot(UP)) < 0.9 else FWD
        X = ref.cross(Y).normalized()
        if i % 2: X = Y.cross(X).normalized()      # baules alternes girades 90°
        out.append(frame3(X, Y, X.cross(Y), p))
    return out, d

prev_q = {}
def key_obj(o, Mw, f):
    loc, q, _ = (rig.matrix_world @ Mw).decompose()
    if o.name in prev_q and q.dot(prev_q[o.name]) < 0: q.negate()
    prev_q[o.name] = q
    o.location = loc; o.rotation_quaternion = q
    o.keyframe_insert("location", frame=f); o.keyframe_insert("rotation_quaternion", frame=f)

stretch = []
for f in range(1, FRAME_END + 1):
    CA, CB = C_A(f), C_B(f)
    key_obj(CUFF[A]["obj"], CA, f); key_obj(CUFF[B]["obj"], CB, f)
    for k, on, clic in ((A, ON_A, CLIC1), (B, ON_B, CLIC2)):
        j = CUFF[k]["jaw_obj"]
        j.rotation_euler = (0, 0, math.radians(CUFF[k]["open_sign"] * jaw_angle(f, on, clic)))
        j.keyframe_insert("rotation_euler", frame=f)
    frames, d = chain_frames(anchor_w(A, CA), anchor_w(B, CB))
    if d > CHAIN_LEN * 1.03: stretch.append((f, round(d / CHAIN_LEN, 2)))
    for o, M in zip(LINK, frames): key_obj(o, M, f)
for o in [c["obj"] for c in CUFF] + LINK + [c["jaw_obj"] for c in CUFF]:
    if o.animation_data and o.animation_data.action:
        o.animation_data.action.name = "ANIM_" + o.name.replace("ANIM_", "") + "_Emmanillat"
log("cadena estirada més d'un 3% (frame, factor):", stretch[:40] if stretch else "cap")

for name, f in (("CLIC1", CLIC1), ("CLIC2", CLIC2), ("TIRADA", TUG)):
    scene.timeline_markers.new(name, frame=f)

# ------------------------------------------------------- verificació ------
body = bpy.data.objects.get("Mesh")
for k, on, side in ((A, ON_A, "L"), (B, ON_B, "R")):
    C_goal = TA_on if k == A else TB_on
    C_got = C_A(on) if k == A else C_B(on)
    log(f"anella {'AB'[k]}: error de la mà en tancar-la {(C_got.translation - C_goal.translation).length*100:.1f} cm")
def ring_low(C, k):
    """Punt més baix de l'anella (z) relatiu a la mesa."""
    Z = C.col[2].to_3d().normalized()
    return C.translation.z - CUFF[k]["r_out"] * math.sqrt(max(0, 1 - Z.z ** 2)) - CUFF[k]["half_th"] * abs(Z.z) - table_z
low = []
for f in range(1, FRAME_END + 1, 3):
    la, lb = ring_low(C_A(f), A), ring_low(C_B(f), B)
    if min(la, lb) < -0.004: low.append((f, round(la * 100, 1), round(lb * 100, 1)))
log("anelles que travessen la mesa (frame, A cm, B cm):", low if low else "cap")
if body:
    from mathutils.bvhtree import BVHTree
    def inside(f):
        ev(f)
        dg = bpy.context.evaluated_depsgraph_get()
        be = body.evaluated_get(dg); me = be.to_mesh()
        res = []
        for c in CUFF:
            o = c["obj"]
            bvh = BVHTree.FromObject(o, dg)
            to_o = o.matrix_world.inverted() @ be.matrix_world
            n = 0
            for v in me.vertices:
                p = to_o @ v.co
                loc, nor, _, d = bvh.find_nearest(p, 0.05)
                if loc is not None and (p - loc).dot(nor) < -0.001: n += 1
            res.append(n)
        be.to_mesh_clear()
        return res
    log("vèrtexs del cos dins de les anelles (A / B):")
    for f in (GRAB_A, PRE_A, ON_A, CLIC1, GRAB_B, ON_B, CLIC2, REST, TUG, FRAME_END):
        r = inside(f); log(f"  f{f:3d}: {r[0]:3d} / {r[1]:3d}")

# ------------------------------------------------------- ajudes d'escena ---
def box(name, center, size):
    me = bpy.data.meshes.new(name)
    hx, hy, hz = (v * 0.5 for v in size)
    vs = [(x, y, z) for x in (-hx, hx) for y in (-hy, hy) for z in (-hz, hz)]
    fs = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    me.from_pydata(vs, [], fs); ob = bpy.data.objects.new(name, me); col.objects.link(ob)
    rotm = Matrix((RIGHT, FWD, UP)).transposed().to_4x4()
    ob.matrix_world = rig.matrix_world @ (Matrix.Translation(center) @ rotm)
    return ob

tc = hip_c + FWD * (table_near + table_depth * 0.5); tc.z = table_z - 0.02
box("ANIM_Mesa", tc, (1.0, table_depth, 0.04))
sc = hip_c.copy(); sc.z = seat_hip_z - 0.12
box("ANIM_Cadira", sc - FWD * 0.05, (0.48, 0.45, 0.06))
box("ANIM_Terra", Vector((hip_c.x, hip_c.y, -0.01)) + FWD * 0.8, (4, 5, 0.02))

def camera(name, pos, target, lens):
    cd = bpy.data.cameras.new(name); cd.lens = lens
    ob = bpy.data.objects.new(name, cd); col.objects.link(ob)
    pw = rig.matrix_world @ pos; tw = rig.matrix_world @ target
    ob.location = pw; ob.rotation_euler = (tw - pw).to_track_quat('-Z', 'Y').to_euler()
    return ob

chest_pt = hip_c + UP * 0.40 + FWD * 0.15
cam_front = camera("ANIM_Cam_Jugador", player_eye, chest_pt, 32)
cam_side  = camera("ANIM_Cam_Lateral", hip_c + RIGHT * 1.6 + FWD * 0.9 + UP * 0.55, hip_c + FWD * 0.40 + UP * 0.30, 35)
wr_mid = (TLo.translation + TRo.translation) * 0.5
cam_hands = camera("ANIM_Cam_Mans", wr_mid + FWD * 0.75 + UP * 0.30, wr_mid - UP * 0.02, 50)
cam_hands.data.clip_start = 0.01

# --------------------------------------------------------- previews -------
if RENDER_PREVIEWS:
    r = scene.render
    old = (r.engine, r.resolution_x, r.resolution_y, r.resolution_percentage, r.filepath, scene.camera)
    old_fmt = r.image_settings.file_format
    r.image_settings.file_format = 'PNG'
    r.engine = 'BLENDER_WORKBENCH'
    r.resolution_x, r.resolution_y, r.resolution_percentage = 640, 360, 100
    try:
        scene.display.shading.color_type = 'TEXTURE'; scene.display.shading.light = 'STUDIO'
    except Exception: pass
    for f_ in [f for f in os.listdir(PREVIEW_DIR) if f.endswith(".png")]:
        os.remove(os.path.join(PREVIEW_DIR, f_))
    for cam, tag, frames in ((cam_front, "jugador", PREVIEW_FRAMES), (cam_side, "lateral", PREVIEW_FRAMES),
                             (cam_hands, "mans", [f for f in PREVIEW_FRAMES if f >= 60])):
        scene.camera = cam
        for f in frames:
            scene.frame_set(f)
            r.filepath = os.path.join(PREVIEW_DIR, f"{tag}_{f:03d}.png")
            bpy.ops.render.render(write_still=True)
    r.engine, r.resolution_x, r.resolution_y, r.resolution_percentage, r.filepath, scene.camera = old
    r.image_settings.file_format = old_fmt

scene.render.fps, scene.render.fps_base = FPS, 1.0
scene.camera = cam_front
scene.frame_set(1)
with open(os.path.join(PREVIEW_DIR, "log.txt"), "w", encoding="utf-8") as fh:
    fh.write("\n".join(LOG))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Raul_esposat.blend"), copy=True)
log("FET. Previews a", PREVIEW_DIR)
