# =============================================================================
#  Raül — animació "Emmanillat" (Lacetania Backshot Rollet)       Blender 5.x
# -----------------------------------------------------------------------------
#  El jugador ha fet servir les esposes: s'enganxen SOLES als canells del Raül
#  (assegut), que només hi reacciona, i perd el torn.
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
#    16-30    les mira
#    30-42    s'aixequen soles i queden suspeses, tremolant; ell s'espanta i aixeca les mans
#    44-59    l'anella A vola al canell esquerre: CLIC1 (marcador -> animation event a Unity)
#    50-65    l'anella B vola al canell dret: CLIC2
#    65-90    es mira les mans emmanillades, les gira
#    96, 106  estira la cadena dues vegades (TIRADA), no se'n surt
#    106-120  deixa les mans emmanillades sobre la mesa; sospira
#    132-175  mira el jugador, emprenyat (pose final: torn perdut)
# =============================================================================

import bpy, math, os, random
from mathutils import Vector, Matrix, Quaternion
from mathutils.kdtree import KDTree

# ---------------------------------------------------------------- ajustos ---
ACTION_NAME = "Raul_Emmanillat"
FPS         = 30
FRAME_END   = 175
SLIDE_END   = 16
LIFT_START, HOVER = 30, 42          # les esposes s'enlairen soles i queden suspeses
HANDS_UP    = (36, 46)              # el Raül s'espanta i aixeca les mans (reflex)
PRE_A, ON_A, CLIC1 = 53, 56, 59     # l'anella A vola al canell esquerre (PRE: només per a la verificació)
PRE_B, ON_B, CLIC2 = 59, 62, 65     # l'anella B vola al canell dret
LOOK_TWIST  = (72, 80, 88)          # es mira les mans i les gira
TUG1, TUG2  = 96, 106               # estirades de la cadena
REST        = 118                   # mans emmanillades sobre la mesa
RING_R      = 0.047       # radi interior de l'anella (m): el canell del model fa ~0.04
WRIST_BACK  = 0.040       # l'anella es posa tant per sobre del canell (avantbraç), per sobre la canellera
OPEN_DEG    = 115.0       # obertura de la mandíbula
HOVER_UP    = 0.17        # alçada de les esposes suspeses sobre la mesa (m)
OFFER_UP    = 0.100       # quant aixeca els canells de l'ensurt (perquè l'anella no toqui la mesa)
RENDER_PREVIEWS = os.environ.get("ESPOSES_PREVIEWS", "1") == "1"
PREVIEW_FRAMES  = [1, 16, 30, 34, 38, 42, 44, 47, 50, 53, 56, 59, 62, 65, 72, 80, 88, 96, 106, 118, 140, 175]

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
CHEST = {1: (0, 0), 16: (3, 0), 30: (4, 0), 36: (2, 0), 44: (-7, 0), 50: (-6, 2), 57: (-5, 3),
         62: (-5, -2), 66: (-3, 0), 72: (4, 0), 88: (6, 0), 96: (9, 0), 100: (5, 0), 106: (10, 0),
         110: (5, 0), 118: (4, 0), 126: (2, 0), 140: (-1, 0), 175: (-2, 0)}
# Cap: mirar avall (+) i girar a l'esquerra (+).
HEAD  = {1: (4, 0), 8: (12, 0), 16: (22, 0), 28: (22, 0), 34: (16, 0), 40: (4, 0), 44: (0, 0),
         50: (8, 6), 56: (16, 8), 59: (18, 9), 62: (16, -7), 66: (18, -8), 72: (22, 0), 80: (24, 6),
         88: (24, -6), 96: (20, 0), 101: (18, 0), 106: (20, 0), 112: (16, 0), 122: (10, 0), 132: (2, 0),
         140: (-4, 0), 152: (-5, 4), 175: (-4, 3)}
for f, (lean, yaw) in CHEST.items():
    set_rot("chest", world_rot_local("chest", LEFT, lean) @ world_rot_local("chest", UP, yaw)); key_rot("chest", f)
for f, (pitch, yaw) in HEAD.items():
    set_rot("head", world_rot_local("head", LEFT, pitch) @ world_rot_local("head", UP, yaw)); key_rot("head", f)
# respiració + ensurt (agafa aire en veure-les volar) + sospir quan les deixa a la mesa
SIGH = {38: 0.0, 43: 0.014, 52: 0.0, 120: 0.0, 126: 0.016, 134: -0.012, 140: 0.0}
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
A, B = 0, 1                       # A: canell esquerre · B: canell dret
def lying(k, toward, pos):
    """Anella estirada a la mesa (eix de l'anella amunt), amb l'àncora cap a `toward`."""
    Y = toward.normalized(); Z = UP.copy(); X = Y.cross(Z)
    P = pos.copy(); P.z = table_z + CUFF[k]["half_th"] + 0.001
    return frame3(X, Y, Z, P)
M_table = hip_c + FWD * 0.40
gapAB = 0.80 * CHAIN_LEN
# cada anella, a la mesa, al costat del canell on anirà (A a l'esquerra del Raül, B a la dreta):
# així, quan vola, no ha de creuar per davant de l'altra ni girar 180°
C_table = {A: lying(A, RIGHT, M_table + LEFT  * (gapAB / 2 + CUFF[A]["anchor"].y)),
           B: lying(B, LEFT,  M_table + RIGHT * (gapAB / 2 + CUFF[B]["anchor"].y))}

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
def outward(side): return LEFT if side == "L" else RIGHT
def twist(T, deg):
    """Gira la mà sobre l'eix dels dits (com qui es mira el canell)."""
    M = (Matrix.Rotation(math.radians(deg), 3, T.col[0].to_3d().normalized()) @ T.to_3x3()).to_4x4()
    M.translation = T.translation
    return M
# Separació dels canells: les àncores apunten l'una cap a l'altra i entre elles hi ha d'haver una mica
# menys que la cadena (es reajusta més avall mesurant-ho).
LAT = 0.5 * (CUFF[A]["anchor"].length + CUFF[B]["anchor"].length) * 0.70 + 0.33 * CHAIN_LEN
REST_UP = CUFF[A]["r_out"] + 0.012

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
def gap_w(k, C): return (C.to_3x3() @ CUFF[k]["gap"]).normalized()

ST = {}
def build_hands(lat_up, lat_rest, tug_up):
    """Totes les claus de les mans. lat_up: canells aixecats (ensurt); lat_rest: repòs a la mesa;
    tug_up: quant separa cada mà a les estirades (amb les mans aixecades)."""
    TLo = hand_at("L", lat_up, 0.50, 0.025 + OFFER_UP, tilt=-0.05)
    TRo = hand_at("R", lat_up, 0.50, 0.025 + OFFER_UP, tilt=-0.05)
    TLr = hand_at("L", lat_rest, 0.46, REST_UP, tilt=0.35)
    TRr = hand_at("R", lat_rest, 0.46, REST_UP, tilt=0.35)
    t0, t1, t2 = LOOK_TWIST
    for side, Tr, To, Trest, sg in (("L", TL, TLo, TLr, 1), ("R", TR, TRo, TRr, -1)):
        out = outward(side)
        clic = CLIC1 if side == "L" else CLIC2
        keys = {1: Tr, HANDS_UP[0]: Tr,
                HANDS_UP[1] - 3: shift(To, UP * 0.02 - FWD * 0.02),      # puja de cop i s'atura
                HANDS_UP[1]: To,
                clic + 1: shift(To, -UP * 0.014 + out * 0.004),          # l'estrebada del clic
                clic + 5: To,
                t0: To, t1: shift(twist(To, 22 * sg), UP * 0.015), t2: shift(twist(To, -14 * sg), UP * 0.01),
                TUG1 - 4: To, TUG1: shift(To, out * tug_up + UP * 0.01), TUG1 + 4: To,
                TUG2 - 3: To, TUG2: shift(To, out * tug_up + UP * 0.012), TUG2 + 5: To,
                REST: Trest, 150: shift(Trest, UP * 0.004), FRAME_END: Trest}
        if side == "L":     # la dreta encara no té l'anella: no s'estrebeja amb el CLIC1 (i viceversa)
            keys[CLIC2 + 1] = To
        for f in sorted(keys): key_hand(side, f, keys[f])
    ST.update(TLo=TLo, TRo=TRo, TLr=TLr, TRr=TRr)
    # anelles al canell: a partir d'ON segueixen l'avantbraç
    ST["TA_on"] = wrist_cuff("L", A, ON_A); ev(ON_A); ST["WA"] = pb["ORG-forearm.L"].matrix.inverted() @ ST["TA_on"]
    ST["TB_on"] = wrist_cuff("R", B, ON_B); ev(ON_B); ST["WB"] = pb["ORG-forearm.R"].matrix.inverted() @ ST["TB_on"]

def on_wrist(k, f):
    ev(f)
    return (pb["ORG-forearm.L"].matrix @ ST["WA"]) if k == A else (pb["ORG-forearm.R"].matrix @ ST["WB"])

def anchor_dist(f):
    return (anchor_w(A, on_wrist(A, f)) - anchor_w(B, on_wrist(B, f))).length / CHAIN_LEN

# Es busquen les separacions on la cadena queda fluixa (SLACK) amb les mans aixecades i en repòs, i
# l'estirada que la deixa just tibant (98 %).
SLACK = 0.82
lat_up = lat_rest = LAT
for it in range(8):
    build_hands(lat_up, lat_rest, 0.0)
    d_up, d_rest = anchor_dist(LOOK_TWIST[0]), anchor_dist(REST)
    log(f"  iteració {it}: mans aixecades a ±{lat_up*100:.1f} cm -> cadena {d_up:.2f}; repòs a ±{lat_rest*100:.1f} cm -> {d_rest:.2f}")
    ok_up, ok_rest = abs(d_up - SLACK) < 0.04, abs(d_rest - SLACK) < 0.04
    if not ok_up: lat_up = max(0.07, lat_up - 0.5 * (d_up - SLACK) * CHAIN_LEN)
    if not ok_rest: lat_rest = max(0.07, lat_rest - 0.5 * (d_rest - SLACK) * CHAIN_LEN)
    if ok_up and ok_rest: break
tug_up = max(0.0, 0.5 * (0.95 - d_up) * CHAIN_LEN)
build_hands(lat_up, lat_rest, tug_up)
TLo, TRo, TA_on, TB_on = ST["TLo"], ST["TRo"], ST["TA_on"], ST["TB_on"]
log(f"mans aixecades a ±{lat_up*100:.1f} cm, repòs a ±{lat_rest*100:.1f} cm, estirada {tug_up*100:.1f} cm per mà "
    f"-> cadena {anchor_dist(TUG1):.2f} / {anchor_dist(TUG2):.2f}")

# Dits: oberts de l'ensurt, es tanquen de cop amb cada clic, punys a les estirades.
OPEN, CALM, FIST = (-4, 0, -6), (20, 18, 8), (62, 56, 30)
for side in "LR":
    clic = CLIC1 if side == "L" else CLIC2
    table = {1: (12, 12, 5), HANDS_UP[0]: (12, 12, 5), HANDS_UP[1] - 3: OPEN, clic - 1: (5, 5, 0),
             clic + 1: (52, 46, 22), clic + 6: CALM, LOOK_TWIST[0]: CALM, TUG1 - 3: CALM, TUG1: FIST,
             TUG1 + 5: (34, 30, 12), TUG2: FIST, TUG2 + 6: (28, 25, 10), REST: (25, 22, 8),
             FRAME_END: (28, 25, 10)}
    for f, fing in table.items(): set_fingers(side, *fing, key_frame=f)

# ------------------------------------------ PAS 4: coure les esposes -------
FLY0 = {A: HOVER + 1, B: HOVER + 6}     # quan surt volant cada anella (arriba a ON_A / ON_B)
ON = {A: ON_A, B: ON_B}
AIM = 0.65                               # quant es giren cap al seu canell mentre floten (0-1)
def smoother(t):
    t = max(0.0, min(1.0, t)); return t * t * t * (t * (6 * t - 15) + 10)
_ON_ROT = {}
def on_rot(k):
    """Orientació de l'anella tancada al canell (els canells no es mouen entre l'ensurt i el clic)."""
    if k not in _ON_ROT: _ON_ROT[k] = on_wrist(k, ON[k]).to_quaternion()
    return _ON_ROT[k]

def hover(k, f):
    """Suspesa sobre les mans del Raül, tremolant una mica i girant-se a poc a poc cap al seu canell
    (així, quan surt volant, ja no ha de fer un gir brusc)."""
    C = C_table[k]
    P = C.translation.copy()
    R = Matrix.Rotation(math.radians(-72), 4, LEFT)
    M = Matrix.Translation(P) @ R @ Matrix.Translation(-P) @ C
    ph = f * 0.45 + 1.7 * k
    wob = Matrix.Rotation(math.radians(5 * math.sin(ph)), 4, FWD) @ Matrix.Rotation(math.radians(4 * math.sin(ph * 1.3 + 0.5)), 4, UP)
    q = (wob.to_3x3() @ M.to_3x3()).to_quaternion()
    qt = on_rot(k)
    if q.dot(qt) < 0: qt = -qt
    q = q.slerp(qt, AIM * smooth((f - LIFT_START) / (FLY0[k] - LIFT_START)))
    out = q.to_matrix().to_4x4()
    out.translation = M.translation + UP * (HOVER_UP + 0.008 * math.sin(f * 0.38 + 2.1 * k)) + FWD * 0.12
    return out

def pre_pose(k, f):
    C = on_wrist(k, f)
    return shift(C, -gap_w(k, C) * 0.09)

def C_cuff(k, f):
    if f <= SLIDE_END: return slide(k, f)
    if f <= LIFT_START: return C_table[k]
    if f <= HOVER:
        t = smooth((f - LIFT_START) / (HOVER - LIFT_START))
        return lerp_M(C_table[k], hover(k, f), t)
    if f <= FLY0[k]: return hover(k, f)
    if f <= ON[k]:
        # un sol vol, amb una sola acceleració i frenada: corba de Bézier que entra al canell per l'obertura
        t = (f - FLY0[k]) / (ON[k] - FLY0[k]); s_ = smoother(t)
        H, W = hover(k, f), on_wrist(k, f)
        P0, P2 = H.translation, W.translation
        P1 = pre_pose(k, f).translation + UP * 0.05
        q0, q1 = H.to_quaternion(), W.to_quaternion()
        if q0.dot(q1) < 0: q1 = -q1
        M = q0.slerp(q1, smoother(min(1.0, t * 1.2))).to_matrix().to_4x4()
        M.translation = P0 * (1 - s_) ** 2 + P1 * (2 * s_ * (1 - s_)) + P2 * s_ ** 2
        return M
    return on_wrist(k, f)

def C_A(f): return C_cuff(A, f)
def C_B(f):
    """L'anella B, mentre no és al canell, l'estira la cadena si l'A s'allunya massa."""
    M = C_cuff(B, f)
    if LIFT_START < f < ON_B:
        a_, b_ = anchor_w(A, C_A(f)), anchor_w(B, M)
        d = (b_ - a_).length
        if d > 0.95 * CHAIN_LEN: M = shift(M, (a_ - b_).normalized() * (d - 0.95 * CHAIN_LEN))
    return M

def jaw_angle(f, on, clic):
    if f <= on: return OPEN_DEG
    if f >= clic: return 0.0
    t = (f - on) / (clic - on)
    return OPEN_DEG * (1 - t * t)

LINK_X = {}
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
        # orientació contínua: la primera baula segueix la del frame anterior, les altres giren 90° respecte
        # de l'anterior (alternes). Amb un eix de referència fix, les baules giraven de cop en posar-se verticals.
        if i == 0:
            prev = LINK_X.get(0)
            X = (prev - Y * prev.dot(Y)) if prev is not None else None
            if X is None or X.length < 1e-3:
                ref = UP if abs(Y.dot(UP)) < 0.9 else FWD
                X = ref.cross(Y)
            X.normalize(); LINK_X[0] = X.copy()
        else:
            X = Y.cross(out[-1].col[0].to_3d()); X = X - Y * X.dot(Y)
            if X.length < 1e-3: X = (UP if abs(Y.dot(UP)) < 0.9 else FWD).cross(Y)
            X.normalize()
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

for name, f in (("CLIC1", CLIC1), ("CLIC2", CLIC2), ("TIRADA", TUG1), ("TIRADA", TUG2)):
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
    for f in (HOVER, PRE_A, ON_A, CLIC1, PRE_B, ON_B, CLIC2, LOOK_TWIST[1], TUG1, TUG2, REST, FRAME_END):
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
