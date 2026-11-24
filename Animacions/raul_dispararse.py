# =============================================================================
#  Raül — animació "Disparar-se" (Lacetania Backshot Rollet)       Blender 5.x
# -----------------------------------------------------------------------------
#  Variant de raul_disparar.py: el Raül es posa la pistola a la templa i es
#  dispara (bala real, estil Buckshot Roulette: sense sang).
#  Ús:
#    1. Obre  Animacions/Raul_final.blend  amb Blender.
#    2. Pestanya "Scripting" > Open > tria aquest fitxer > botó ▶ (Run Script).
#    3. Crea l'acció "Raul_DispararSe" (frames 1-120, 30 fps), renderitza
#       previsualitzacions a Animacions/previews/se/ i desa una còpia a
#       Animacions/Raul_dispararse.blend.
#
#  Es pot tornar a executar tantes vegades com calgui: esborra el que va crear
#  abans (tot el que comença per "ANIM_" i l'acció "Raul_DispararSe").
#
#  Fases (frames a 30 fps):
#    1-15   agafar la pistola de la mesa
#    15-40  aixecar-la i posar-se-la a la templa dreta
#    40-70  tensió (tremolor, mira avall, mira el jugador, tanca els ulls)
#    70     TRET  (marcador "DISPAR" -> animation event a Unity)
#    70-92  el cap surt disparat cap a l'esquerra i cau enrere a la cadira;
#           el braç cau i la pistola li rellisca de la mà fins a terra (80-92)
#    92-120 immòbil
# =============================================================================

import bpy, math, os, random
from mathutils import Vector, Matrix, Quaternion

# ---------------------------------------------------------------- ajustos ---
ACTION_NAME = "Raul_DispararSe"
FPS         = 30
FRAME_END   = 120
FRAME_SHOT  = 70
AIM_F       = 40          # la pistola arriba a la templa (pose del calibratge)
HOLD_START  = 15          # la mà agafa la pistola
HOLD_END    = 80          # la mà deixa anar la pistola (cau a terra)
GUN_LENGTH  = 0.245       # llargada de la pistola (m). Una Luger real fa 0.222
GRIP_CURL   = 70.0        # tancament dels dits (es reajusta sol perquè no travessin la pistola)
CALIBRATE   = True        # busca la posició de la mà que no travessa la pistola
GRIP_ANGLE  = 15.0        # inclinació mà/canó (graus)
RECOIL_DEG  = 25.0        # quant puja el canó amb el tret
TEMPLE_GAP  = 0.012       # boca del canó - pell de la templa (m)
RENDER_PREVIEWS = True
PREVIEW_FRAMES  = [1, 15, 25, 33, 40, 50, 60, 69, 70, 71, 73, 76, 80, 84, 92, 120]

size_k_     = GUN_LENGTH / 0.245   # els ajustos en cm són per a GUN_LENGTH = 0.245
HERE        = os.path.dirname(bpy.data.filepath) or os.path.expanduser("~")
_GUN_REL    = ("JuegoUnity", "Assets", "Juego", "Models", "Arma", "Extraido", "2", "model.fbx")
_GUN_CANDIDATES = [os.path.join(HERE, "..", "LacetaniaBackshotRollet", *_GUN_REL),   # estructura del repo
                   os.path.join(HERE, "..", *_GUN_REL)]                              # còpia local antiga
GUN_FBX     = os.path.normpath(next((p for p in _GUN_CANDIDATES if os.path.exists(p)), _GUN_CANDIDATES[0]))
PREVIEW_DIR = os.path.join(HERE, "previews", "se")
os.makedirs(PREVIEW_DIR, exist_ok=True)
LOG = []
def log(*a):
    s = " ".join(str(x) for x in a); LOG.append(s); print("[DispararSe]", s)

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
for m in list(scene.timeline_markers):
    if m.name == "DISPAR": scene.timeline_markers.remove(m)

scene.render.fps = FPS
scene.frame_start, scene.frame_end = 1, FRAME_END
scene.frame_set(1)
bpy.context.view_layer.update()

col = bpy.data.collections.get("ANIM_Ajudes") or bpy.data.collections.new("ANIM_Ajudes")
if col.name not in scene.collection.children:
    scene.collection.children.link(col)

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

def gun_frame(B, U, P):
    """Sistema de la pistola: X = dreta, Y = canó, Z = amunt, origen = empunyadura."""
    B = B.normalized(); U = (U - B * U.dot(B)).normalized(); R = B.cross(U)
    M = Matrix((R, B, U)).transposed().to_4x4(); M.translation = P
    return M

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
    """Rotació al voltant d'un eix de l'armadura, expressada a l'espai local del bone (aprox. repòs)."""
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

# ------------------------------------------------------- mesures del rig ---
UP    = Vector((0, 0, 1))
LEFT  = (rest_head("ORG-hand.L") - rest_head("ORG-hand.R")); LEFT.z = 0; LEFT.normalize()
FWD   = LEFT.cross(UP).normalized()
RIGHT = -LEFT
log("rig scale", tuple(round(v, 3) for v in rig.matrix_world.to_scale()), "FWD", tuple(round(v, 2) for v in FWD))

hip_z    = rest_head("ORG-thigh.L").z
shin_len = (rest_tail("ORG-shin.L") - rest_head("ORG-shin.L")).length
ankle_z  = rest_head("ORG-foot.L").z
seat_hip_z = shin_len + ankle_z + 0.02
drop     = hip_z - seat_hip_z
hip_c    = (rest_head("ORG-thigh.L") + rest_head("ORG-thigh.R")) * 0.5
hip_c.z  = seat_hip_z
arm_len  = ((rest_head("ORG-forearm.R") - rest_head("ORG-upper_arm.R")).length +
            (rest_head("ORG-hand.R") - rest_head("ORG-forearm.R")).length)
table_z  = seat_hip_z + 0.22
table_near = 0.22
table_depth = 1.30
eye_z    = rest_head("ORG-spine.006").z - drop + 0.08
player_eye = hip_c + FWD * (table_near + table_depth + 0.35); player_eye.z = eye_z
log(f"hip {hip_z:.3f} seat {seat_hip_z:.3f} drop {drop:.3f} arm {arm_len:.3f} table {table_z:.3f}")

def hand_rest_frame(side):
    w = rest_head(f"ORG-hand.{side}")
    fwd = rest_head(f"ORG-f_middle.01.{side}") - w
    thumb_side = rest_head(f"ORG-f_index.01.{side}") - rest_head(f"ORG-f_pinky.01.{side}")
    return basis(fwd, thumb_side, w), fwd.length

SEM_REST = {}; HAND_LEN = {}
for s in "LR":
    SEM_REST[s], HAND_LEN[s] = hand_rest_frame(s)

def ctrl_from_sem(side, T_sem):
    """Matriu del control hand_ik a partir del sistema semàntic de la mà (canell, dits, polze)."""
    return T_sem @ SEM_REST[side].inverted() @ bones[f"hand_ik.{side}"].matrix_local

# ---------------------------------------------------------- props del rig --
for s in "LR":
    set_prop(f"upper_arm_parent.{s}", "IK_FK", 0.0)        # braços en IK
    set_prop(f"upper_arm_parent.{s}", "IK_Stretch", 0.0)   # sense estirar
    set_prop(f"upper_arm_parent.{s}", "pole_vector", 1)    # colze amb pole
    set_prop(f"thigh_parent.{s}", "IK_FK", 1.0)            # cames en FK

# ------------------------------------------------------- PAS 1: cos --------
# Assegut: baixar torso i doblegar cames.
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
log("thigh angle", thigh_angle("L"))

# Pit: inclinació endavant (+), gir cap a l'esquerra (+) i decantament cap a l'esquerra (+), en graus.
CHEST = {1: (0, 0, 0), 10: (4, 0, 0), 15: (8, 0, 0), 25: (3, -3, 0), 40: (2, -4, 0), 69: (3, -4, 0),
         70: (3, -4, 0), 72: (-6, 8, 5), 76: (-14, 11, 8), 84: (-19, 9, 7), 92: (-18, 9, 7),
         120: (-18, 9, 7)}
# Cap: mirar avall (+), girar a l'esquerra (+) i decantar-se cap a l'esquerra (+).
# Entre AIM_F i el tret el cap es mou poc: la pistola el segueix (enganxada a la templa).
HEAD  = {1: (6, 0, 0), 10: (18, -12, 0), 15: (20, -14, 0), 25: (8, -8, 0), 40: (4, -2, 3),
         48: (12, -2, 4), 56: (13, 0, 4), 61: (0, 0, 3), 66: (3, 0, 5), 69: (6, 0, 7), 70: (6, 0, 7),
         71: (2, 14, 13), 73: (-6, 18, 17), 78: (-14, 14, 19), 86: (-24, 10, 17), 92: (-23, 10, 18),
         120: (-23, 10, 18)}
def lean_rot(bone, pitch, yaw, roll):
    return (world_rot_local(bone, LEFT, pitch) @ world_rot_local(bone, UP, yaw)
            @ world_rot_local(bone, FWD, -roll))
for f, v in CHEST.items():
    set_rot("chest", lean_rot("chest", *v)); key_rot("chest", f)
for f, v in HEAD.items():
    set_rot("head", lean_rot("head", *v)); key_rot("head", f)
# respiració: més ràpida i fonda durant la tensió; s'atura amb el tret
for f in list(range(1, AIM_F, 12)) + list(range(AIM_F, FRAME_SHOT, 6)) + [FRAME_SHOT, 74, 82, 92, FRAME_END]:
    if f < AIM_F:    br = 0.006 * math.sin(f / FPS * 2 * math.pi * 0.45)
    elif f < FRAME_SHOT: br = 0.010 * math.sin((f - AIM_F) / FPS * 2 * math.pi * 0.9)
    else:            br = -0.03 * min(1.0, (f - FRAME_SHOT) / 14)   # s'enfonsa a la cadira
    pb["torso"].location = torso_loc + rest3("torso").inverted() @ Vector((0, 0, br)); key_loc("torso", f)

rig.animation_data.action.name = ACTION_NAME

# --------------------------------------------------------- la pistola ------
def import_gun():
    before = set(bpy.data.objects)
    ok = False
    for op in ("import_scene.fbx", "wm.fbx_import"):
        try:
            mod, name = op.split("."); getattr(getattr(bpy.ops, mod), name)(filepath=GUN_FBX); ok = True; break
        except Exception as e:
            log("import", op, "ha fallat:", e)
    if not ok: raise RuntimeError("No s'ha pogut importar " + GUN_FBX)
    new = [o for o in bpy.data.objects if o not in before]
    # Peces soltes del model (a Unity també s'amaguen): la Luger ve mig desmuntada.
    LOOSE = ("Circle.004", "Circle.005", "Cube.002")
    log("peces importades:", sorted(o.name for o in new if o.type == 'MESH'))
    for o in list(new):
        if o.type == 'MESH' and any(o.name == n or o.name.startswith(n + ".") for n in LOOSE):
            new.remove(o); bpy.data.objects.remove(o, do_unlink=True)
    meshes = [o for o in new if o.type == 'MESH']
    # El guardamonte és la peça "Circle.003": el gallet és a la part de darrere de l'anella.
    global GUARD_WORLD
    GUARD_WORLD = None
    for o in meshes:
        if o.name == "Circle.003" or o.name.startswith("Circle.003."):
            pts = [o.matrix_world @ v.co for v in o.data.vertices]
            lo = Vector([min(p[i] for p in pts) for i in range(3)])
            hi = Vector([max(p[i] for p in pts) for i in range(3)])
            GUARD_WORLD = (lo, hi)
    for o in meshes:
        mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
    for o in new:
        if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
    with bpy.context.temp_override(active_object=meshes[0], object=meshes[0],
                                   selected_objects=meshes, selected_editable_objects=meshes):
        bpy.ops.object.join()
    g = meshes[0]; g.name = "ANIM_Pistola"; g.data.name = "ANIM_Pistola"
    g.data.transform(g.matrix_world); g.matrix_world = Matrix.Identity(4)
    for c in g.users_collection: c.objects.unlink(g)
    col.objects.link(g)
    return g

gun = import_gun()
V = [v.co.copy() for v in gun.data.vertices]
ext = [max(v[i] for v in V) - min(v[i] for v in V) for i in range(3)]
s = GUN_LENGTH / max(ext)
gun.data.transform(Matrix.Scale(s, 4)); V = [v * s for v in V]; ext = [e * s for e in ext]
order = sorted(range(3), key=lambda i: -ext[i]); A, H = order[0], order[1]
hmin = min(v[H] for v in V); hr = ext[H]
top = [v for v in V if v[H] > hmin + 0.7 * hr]; bot = [v for v in V if v[H] < hmin + 0.3 * hr]
span = lambda vs: (max(v[A] for v in vs) - min(v[A] for v in vs)) if vs else 1e9
grip_is_bottom = span(bot) < span(top)
grip_band = bot if grip_is_bottom else top
axisv = lambda i, sg: Vector([sg if k == i else 0 for k in range(3)])
U_g = axisv(H, 1 if grip_is_bottom else -1)
gc = sum(grip_band, Vector()) / len(grip_band)
amin = min(v[A] for v in V); amax = max(v[A] for v in V)
B_g = axisv(A, 1 if (amax - gc[A]) > (gc[A] - amin) else -1)
grip_point = gc + U_g * 0.2 * hr
Mg = gun_frame(B_g, U_g, grip_point)
gun.data.transform(Mg.inverted())
gun.rotation_mode = 'QUATERNION'
gun_half_thick = ext[order[2]] * 0.5
# Punt del gallet en l'espai de la pistola (X dreta, Y canó, Z amunt; origen a l'empunyadura).
if GUARD_WORLD:
    to_local = Mg.inverted() @ Matrix.Scale(s, 4)
    c_ = to_local @ ((GUARD_WORLD[0] + GUARD_WORLD[1]) * 0.5)
    guard_len = (GUARD_WORLD[1][A] - GUARD_WORLD[0][A]) * s
    TRIGGER = Vector((0.0, c_.y - 0.15 * guard_len, c_.z))
    # Punt on va l'eix del dit: just davant la fulla del gallet (y 8.2-9.4 cm) i a la part baixa (z 3.5-6 cm).
    TRIGGER += Vector((0.0, 0.003, -0.008)) * size_k_
else:
    TRIGGER = Vector((0.0, 0.04 * GUN_LENGTH / 0.222, 0.03))
log("gallet (espai pistola, cm):", tuple(round(v * 100, 1) for v in TRIGGER))
log("pistola: eixos ext", [round(e, 3) for e in ext], "canó", tuple(B_g), "amunt", tuple(U_g))

# Mà dreta respecte la pistola (sistema semàntic dins l'espai de la pistola).
a = math.radians(GRIP_ANGLE); hl = HAND_LEN["R"]
fwd_l  = Vector((0, math.cos(a), -math.sin(a)))
side_l = Vector((0, math.sin(a), math.cos(a)))
size_k  = GUN_LENGTH / 0.222
GRIP_UP = 0.025 * size_k  # puja la mà dins l'empunyadura
HAND_SHIFT = Vector()     # desplaçament (Y, Z) de la mà perquè l'índex arribi al gallet (calibratge)
INDEX_BACK = 0.055        # nus de l'índex: tant darrere del gallet (la pell polze-índex a l'esquena de l'empunyadura)...
INDEX_DOWN = 0.0          # ...i tant per sota (m, espai de la pistola)
def make_K(palm_off):
    """palm_off: distància del canell (centre de la mà) a l'eix de l'empunyadura, cap a la dreta de l'arma."""
    return basis(fwd_l, side_l, Vector((palm_off, 0, 0)) - fwd_l * (0.5 * hl) + side_l * GRIP_UP + HAND_SHIFT)
PALM_OFF = gun_half_thick + 0.016
K = make_K(PALM_OFF); K_inv = K.inverted()

def eval_head(n): return pb[n].head.copy()

# ------------------------------------------------- dits (sense claus) ------
def curl_sign(chain):
    """Girar +X en local mou la punta cap a l'eix Z local del bone: si Z mira al palmell, +X tanca el dit."""
    side = chain[-1]
    name2 = chain.replace(".01.", ".02.")
    palm = -SEM_REST[side].col[2].to_3d() if side == "R" else SEM_REST[side].col[2].to_3d()
    return 1 if rest3(name2).col[2].dot(palm) > 0 else -1

FINGERS = ["thumb", "f_index", "f_middle", "f_ring", "f_pinky"]
SIGN = {}
for s_ in "LR":
    for fn in FINGERS:
        n = f"{fn}.01.{s_}"
        if n in pb and n.replace(".01.", ".02.") in pb:
            SIGN[(fn, s_)] = curl_sign(n)

THUMB_GAP = 0.017         # separació de la punta del polze respecte la cara dreta de l'arma (m)
THUMB_Q = None            # rotació local del polze quan aguanta l'arma (es calcula al calibratge)

def get_rot(bone):
    b = pb[bone]
    if b.rotation_mode == 'QUATERNION': return b.rotation_quaternion.copy()
    if b.rotation_mode == 'AXIS_ANGLE':
        a_ = b.rotation_axis_angle; return Quaternion(Vector(a_[1:]), a_[0])
    return b.rotation_euler.to_quaternion()

def set_fingers(s, curl, index=None, thumb=None, key_frame=None, thumb_q=None, index_angles=None):
    for fn in FINGERS:
        if (fn, s) not in SIGN: continue
        c = curl
        if fn == "f_index" and index is not None: c = index
        if fn == "thumb": c = thumb if thumb is not None else curl * 0.4
        for ji, (j, k) in enumerate(((".01.", 0.8), (".02.", 1.0), (".03.", 0.7))):
            n = f"{fn}{j}{s}"
            if n not in pb: continue
            if fn == "thumb" and thumb_q is not None:
                q = thumb_q[ji]
            elif fn == "f_index" and index_angles is not None:
                q = Quaternion(Vector((1, 0, 0)), math.radians(SIGN[(fn, s)] * index_angles[ji]))
                if ji == 0: q = Quaternion(Vector((0, 0, 1)), math.radians(index_angles[3])) @ q   # abducció
            else:
                q = Quaternion(Vector((1, 0, 0)), math.radians(SIGN[(fn, s)] * c * k))
            set_rot(n, q)
            if key_frame is not None: key_rot(n, key_frame)

def grip_fingers(curl, trigger=False):
    """(dits, índex, polze) per a un tancament donat."""
    return curl, curl * (0.95 if trigger else 0.65), curl * 0.45

# ------------------------------------------------------ PAS 2: mans -------
scene.frame_set(HOLD_START); bpy.context.view_layer.update()
S_grab = eval_head("ORG-upper_arm.R")
B_t = (FWD * math.cos(math.radians(50)) + LEFT * math.sin(math.radians(50)))
P_t = Vector((S_grab.x, S_grab.y, 0)) + FWD * 0.36 + LEFT * 0.05
P_t.z = table_z + gun_half_thick
G_table = gun_frame(B_t, UP.cross(B_t), P_t)
# gun_frame posa R = B x U; amb U = UP x B la dreta queda cap amunt (mà per sobre).
w = (G_table @ K).translation
if (w - S_grab).length > 0.93 * arm_len:
    d = (w - S_grab).length - 0.93 * arm_len
    dirh = (w - S_grab); dirh.z = 0; dirh.normalize()
    G_table.translation -= dirh * d
    log("pistola apropada", round(d, 3))

# Templa dreta: es mesura la malla del cap avaluada a AIM_F (espai del rig).
scene.frame_set(AIM_F); bpy.context.view_layer.update()
HEAD_BONE = "ORG-spine.006" if "ORG-spine.006" in pb else "head"
body_ = bpy.data.objects["Mesh"]
hg = {g.index for g in body_.vertex_groups if g.name == "DEF-head"}
dg = bpy.context.evaluated_depsgraph_get(); be = body_.evaluated_get(dg); me = be.to_mesh()
to_rig = rig.matrix_world.inverted() @ be.matrix_world
hv = [to_rig @ me.vertices[v.index].co for v in body_.data.vertices
      if v.groups and max(v.groups, key=lambda e: e.weight).group in hg]
be.to_mesh_clear()
hc = sum(hv, Vector()) / len(hv)
# El cap és low-poly (~40 vèrtexs): amplada simètrica a l'alçada dels ulls/templa.
band = [p for p in hv if abs(p.z - (hc.z + 0.02)) < 0.06]
half_w = max(abs((p - hc).dot(RIGHT)) for p in band)
temple = hc + RIGHT * half_w + FWD * 0.02 + UP * 0.02
log(f"cap: {len(hv)} vèrtexs, centre {tuple(round(v, 3) for v in hc)}, templa a {half_w*100:.1f} cm del centre")
# Boca del canó en l'espai de la pistola.
GV = [v.co for v in gun.data.vertices]
my = max(v.y for v in GV)
front = [v for v in GV if v.y > my - 0.01]
MUZZLE = Vector((0.0, my, sum(v.z for v in front) / len(front)))
# Canó cap a l'esquerra (cap al cap), una mica endavant i avall; la pistola dreta.
B_a = (LEFT + FWD * 0.12 - UP * 0.10).normalized()
G_aim = gun_frame(B_a, UP, Vector())
G_aim.translation = temple + B_a * -TEMPLE_GAP - G_aim.to_3x3() @ MUZZLE
log(f"boca del canó (espai pistola, cm): {tuple(round(v*100, 1) for v in MUZZLE)}")
HEAD_AIM = pb[HEAD_BONE].matrix.copy()

def head_follow(G, f):
    """La pistola es manté enganxada a la templa encara que el cap es mogui."""
    scene.frame_set(f); bpy.context.view_layer.update()
    return pb[HEAD_BONE].matrix @ HEAD_AIM.inverted() @ G

# ------------------------------------- calibratge: la mà no ha de travessar --
from mathutils.bvhtree import BVHTree
body = bpy.data.objects.get("Mesh")

def hand_vertex_sets():
    def groups(*prefixes):
        return {g.index for g in body.vertex_groups if g.name.endswith(".R") and g.name.startswith(prefixes)}
    pg, fg, tg = groups("DEF-hand", "DEF-palm"), groups("DEF-f_"), groups("DEF-thumb")
    palm, fing, thumb = [], [], []
    for v in body.data.vertices:
        best = max(v.groups, key=lambda e: e.weight, default=None)
        if best is None or best.weight < 0.3: continue
        if best.group in pg: palm.append(v.index)
        elif best.group in fg: fing.append(v.index)
        elif best.group in tg: thumb.append(v.index)
    return palm, fing, thumb

G_cur = None             # pistola tal com queda a la mà avaluada (calibratge)
def pose_hand(palm_off, curl, thumb_q=None, frame=AIM_F):
    scene.frame_set(frame)
    pb["hand_ik.R"].matrix = ctrl_from_sem("R", G_aim @ make_K(palm_off))
    set_fingers("R", *grip_fingers(curl), thumb_q=thumb_q)
    rig.update_tag(); bpy.context.view_layer.update()
    # La pistola segueix l'ORG-hand avaluat, igual que a la cocció (PAS 4): el control i l'os
    # avaluat no coincideixen exactament, i el calibratge ha de veure la mateixa relació mà-arma.
    global G_cur
    T_sem = pb["ORG-hand.R"].matrix @ bones["ORG-hand.R"].matrix_local.inverted() @ SEM_REST["R"]
    G_cur = T_sem @ make_K(palm_off).inverted()
    gun.matrix_world = rig.matrix_world @ G_cur
    gun.update_tag(); bpy.context.view_layer.update()

def thumb_on_side():
    """Polze estirat endavant pel costat dret de l'arma (on hi ha el palmell), separat de la cara
    lateral: no creua l'arma i per tant no la travessa. Cal la mà ja posada (pose_hand)."""
    t = pb["thumb.01.R"]
    set_rot("thumb.01.R", Quaternion()); rig.update_tag(); bpy.context.view_layer.update()
    Mcur = t.matrix.copy()
    G_inv = G_cur.inverted()
    base = G_inv @ Mcur.translation                       # base del polze en l'espai de l'arma
    L = sum(bones[f"thumb.0{i}.R"].length for i in (1, 2, 3) if f"thumb.0{i}.R" in bones)
    side_x = max(base.x, gun_half_thick + THUMB_GAP)      # sempre fora de la cara dreta
    tip = Vector((side_x, base.y + 0.92 * L, min(base.z, TRIGGER.z + 0.035) - 0.004))
    d = (G_cur.to_3x3() @ (tip - base)).normalized()
    log(f"  polze: base {tuple(round(v*100,1) for v in base)} cm -> punta {tuple(round(v*100,1) for v in tip)} cm")
    tip_w = G_cur @ tip; base_w = Mcur.translation
    q = Mcur.col[1].to_3d().normalized().rotation_difference(d)
    def def_bone(n): return pb["DEF-" + n] if "DEF-" + n in pb else pb[n]
    # .02 i .03 porten COPY_ROTATION (X, OFFSET) del pare: el gir de .01 es propaga en cascada i
    # doblegaria el polze cap a fora. Per això: es busca el gir propi que deixa cada falange alineada
    # amb el polze, i es reorienta .01 fins que la punta real de la cadena cau al punt objectiu.
    for it in range(4):
        Mnew = (q.to_matrix() @ Mcur.to_3x3()).to_4x4(); Mnew.translation = Mcur.translation
        t.matrix = Mnew
        rig.update_tag(); bpy.context.view_layer.update()
        qs = [get_rot("thumb.01.R")]
        for n in ("thumb.02.R", "thumb.03.R"):
            def bend(a):
                set_rot(n, Quaternion(Vector((1, 0, 0)), math.radians(a)))
                rig.update_tag(); bpy.context.view_layer.update()
                b_ = def_bone(n)
                return (b_.tail - b_.head).normalized().angle(d)
            best = min(range(-90, 91, 4), key=bend)
            best = min(range(best - 3, best + 4), key=bend)
            bend(best); qs.append(get_rot(n))
        got = def_bone("thumb.03.R").tail
        err = (got - tip_w).length
        q = (got - base_w).normalized().rotation_difference((tip_w - base_w).normalized()) @ q
    chain = [G_inv @ def_bone(f"thumb.0{i}.R").tail for i in (1, 2, 3)]
    log(f"  polze: punta real a {err*100:.1f} cm de l'objectiu; falanges a x =",
        ", ".join(f"{c.x*100:.1f}" for c in chain), "cm")
    return tuple(qs)

GUN_BVH = None            # malla de la pistola en el seu espai (per mesurar distàncies)
def gun_clear(p):
    """Distància (m) d'un punt (espai pistola) a la superfície; negativa si és a dins."""
    loc, nor, _, d = GUN_BVH.find_nearest(p, 1.0)
    return d if (p - loc).dot(nor) >= 0 else -d

def seg_clear(a, b, t0=0.0):
    return min(gun_clear(a.lerp(b, t0 + (1 - t0) * i / 10)) for i in range(11))

def aim_bone(n, d, iters=6):
    """Gira el bone n (rotació local) fins que l'os DEF que deforma la malla apunta cap a d (espai rig)."""
    for _ in range(iters):
        b_ = pb["DEF-" + n] if "DEF-" + n in pb else pb[n]
        r = (b_.tail - b_.head).normalized().rotation_difference(d.normalized())
        if r.angle < 0.002: break
        R = pb[n].matrix.to_3x3()
        set_rot(n, get_rot(n) @ (R.inverted() @ r.to_matrix() @ R).to_quaternion())
        rig.update_tag(); bpy.context.view_layer.update()

def thumb_wrap(radius):
    """Agafada real: el polze surt de darrere l'empunyadura (la pell entre polze i índex a l'esquena)
    i va endavant pel costat esquerre de l'arma, a `radius` de la superfície. Cal pose_hand."""
    names = [f"thumb.0{i}.R" for i in (1, 2, 3)]
    for n in names: set_rot(n, Quaternion())
    rig.update_tag(); bpy.context.view_layer.update()
    G_inv = G_cur.inverted()
    base = G_inv @ pb[names[0]].head
    L1 = bones[names[0]].length; L23 = bones[names[1]].length + bones[names[2]].length
    # 1) metacarpià: de la base, per darrere l'empunyadura, fins al costat esquerre
    best = None
    for xi in range(12):
        x = -(gun_half_thick + 0.002 + 0.0015 * xi)
        for zi in range(-16, 5):
            z = base.z + 0.0015 * zi
            r2 = L1 ** 2 - (x - base.x) ** 2 - (z - base.z) ** 2
            if r2 < 0: continue
            p1 = Vector((x, base.y + math.sqrt(r2), z))
            c = min(seg_clear(base, p1, 0.3), gun_clear(p1) - 0.002)
            cost = abs(z - base.z + 0.006) + 0.5 * abs(x + gun_half_thick + radius)
            if c < radius: cost += 10 + (radius - c)
            if best is None or cost < best[0]: best = (cost, p1, c)
    _, p1, c1 = best
    # 2) falanges: endavant (i una mica avall) arran del costat esquerre
    best = None
    for beta in range(-10, 46, 3):
        for dxi in range(-6, 9):
            dv = Vector((0.001 * dxi, math.cos(math.radians(beta)), -math.sin(math.radians(beta))))
            tip = p1 + dv.normalized() * L23
            c = seg_clear(p1, tip, 0.15)
            cost = abs(c - radius) + 0.0001 * abs(beta - 12) + (10 if c < radius else 0)
            if best is None or cost < best[0]: best = (cost, tip, c)
    _, tip, c2 = best
    log(f"  polze (rodejant): base {tuple(round(v*100,1) for v in base)} -> nus {tuple(round(v*100,1) for v in p1)}"
        f" -> punta {tuple(round(v*100,1) for v in tip)} cm (marge {c1*100:.1f} / {c2*100:.1f} cm)")
    P1w, Tw = G_cur @ p1, G_cur @ tip
    def def_bone(n): return pb["DEF-" + n] if "DEF-" + n in pb else pb[n]
    for _ in range(4):   # .02/.03 copien el gir X de l'anterior: s'itera tota la cadena
        aim_bone(names[0], P1w - def_bone(names[0]).head)
        aim_bone(names[1], Tw - def_bone(names[1]).head)
        aim_bone(names[2], Tw - def_bone(names[1]).head)
    err = (def_bone(names[2]).tail - Tw).length
    chain = [G_inv @ def_bone(n).tail for n in names]
    log(f"  polze: punta real a {err*100:.1f} cm de l'objectiu; nusos a",
        "; ".join(f"({c.x*100:.1f}, {c.y*100:.1f}, {c.z*100:.1f})" for c in chain), "cm")
    return tuple(get_rot(n) for n in names)

def thumb_lifted():
    """Polze aixecat per darrere l'arma: pas intermedi entre el costat dret i el rodejant
    (si s'interpolés directament, travessaria l'empunyadura). Cal pose_hand."""
    names = [f"thumb.0{i}.R" for i in (1, 2, 3)]
    best = None
    for back in (0.0, 0.3, 0.6):
        for right in (0.0, 0.3, 0.6):
            for n in names: set_rot(n, Quaternion())
            rig.update_tag(); bpy.context.view_layer.update()
            d = G_cur.to_3x3() @ Vector((right, -back, 1.0)).normalized()
            for _ in range(3):
                for n in names: aim_bone(n, d)
            r = penetration([thumb_ids])[0]
            if best is None or r < best[0]: best = (r, tuple(get_rot(n) for n in names), (right, back))
    log(f"  polze aixecat (transició): direcció dreta {best[2][0]}, enrere {best[2][1]} -> dins: {best[0]}")
    return best[1]

THUMB_STEPS = 8           # mostres de la transició costat dret -> rodejant (una clau cada 2 frames)
def thumb_path(q_side, q_lift, q_wrap):
    """Transició suau del polze: cada falange interpola la seva rotació amb una corba de Bézier esfèrica
    costat -> (cap a l'aixecat) -> rodejant, amb arrencada i parada suaus. Interpolar els quaternions
    (i no direccions) evita salts de gir al voltant de l'eix del dit. Cal pose_hand."""
    names = [f"thumb.0{i}.R" for i in (1, 2, 3)]
    def fix(q, ref):
        q = q.copy()
        if q.dot(ref) < 0: q.negate()
        return q
    def make(w):
        """w: quant s'acosta el punt de control a la pose aixecada (0 = camí directe, travessa l'arma)."""
        path = []
        for k in range(THUMB_STEPS):
            t = k / (THUMB_STEPS - 1)
            t = t * t * (3 - 2 * t)
            qs = []
            for a_, b_, c_ in zip(q_side, q_lift, q_wrap):
                c_ = fix(c_, a_); mid = a_.slerp(c_, 0.5)
                b_ = mid.slerp(fix(b_, mid), w)
                qs.append(a_.slerp(b_, t).slerp(b_.slerp(c_, t), t))
            path.append(tuple(qs))
        pen = []
        for qs in path:
            for n, q in zip(names, qs): set_rot(n, q)
            rig.update_tag(); bpy.context.view_layer.update()
            pen.append(penetration([thumb_ids])[0])
        return path, pen
    for w in (0.2, 0.3, 0.4, 0.5, 0.6, 0.8, 1.0):   # el mínim aixecament que no travessa l'arma
        path, pen = make(w)
        if max(pen) <= 3: break
    # el test compta vèrtexs del polze dins l'arma, però no les puntes del toggle que travessen la pell: marge
    w = min(1.0, w + 0.2); path, pen = make(w)
    jumps = [max(math.degrees(qa.rotation_difference(qb).angle) for qa, qb in zip(a_, b_))
             for a_, b_ in zip(path, path[1:])]
    log(f"  transició del polze (aixecament {w}): gir màxim entre claus", ", ".join(f"{j_:.0f}°" for j_ in jumps),
        "| vèrtexs dins", pen)
    return path

INDEX_HOLD = None         # angles (01, 02, 03, abducció) de l'índex sobre el gallet
INDEX_PULL = None         # ... i amb el gallet estirat (tret)
TRIGGER_PULL = 0.006      # recorregut del gallet (m)

def solve_index(back=0.0):
    """Cinemàtica directa del dit índex: busca els angles que posen la punta sobre el gallet
    (back: el gallet estirat tants metres enrere). Cal la mà ja posada (pose_hand)."""
    names = [f"f_index.0{i}.R" for i in (1, 2, 3)]
    if not all(n in pb for n in names): return None
    for n in names: set_rot(n, Quaternion())
    rig.update_tag(); bpy.context.view_layer.update()
    M1 = pb[names[0]].matrix.copy()
    rest = [bones[n].matrix_local for n in names]
    rel = [rest[0].inverted() @ rest[1], rest[1].inverted() @ rest[2]]
    L3 = bones[names[2]].length
    sg = SIGN[("f_index", "R")]
    target = G_cur @ (TRIGGER - Vector((0, back, 0)))
    Rx = lambda a: Matrix.Rotation(math.radians(sg * a), 4, 'X')
    Rz = lambda a: Matrix.Rotation(math.radians(a), 4, 'Z')
    best = None
    for b1 in range(-45, 46, 3):          # abducció (gir lateral del primer falange)
        for a1 in range(-40, 91, 2):
            A1 = M1 @ Rz(b1) @ Rx(a1)
            for a2 in range(0, 111, 3):
                a3 = 0.7 * a2
                A3 = A1 @ rel[0] @ Rx(a2) @ rel[1] @ Rx(a3)
                tip = A3 @ Vector((0, 0.8 * L3, 0))
                # cost: distància + petita penalització per postures forçades
                dd = (tip - target).length
                cost = dd + 0.0001 * abs(b1) + 0.0002 * max(0, -a1)
                if best is None or cost < best[0]: best = (cost, dd, a1, a2, a3, b1)
    _, dd, a1, a2, a3, b1 = best
    log(f"  índex (aprox. analítica): {a1}°, {a2}°, {a3:.0f}°, abducció {b1}° (a {dd*100:.1f} cm)")
    # Refinament amb el rig avaluat: .02/.03 porten COPY_ROTATION i la malla segueix els DEF,
    # així que la cinemàtica analítica no és exacta.
    LIM = ((-40, 90), (0, 110), (0, 90), (-45, 45))
    def cost(ang):
        set_fingers("R", 0, index_angles=ang, thumb_q=THUMB_Q)
        rig.update_tag(); bpy.context.view_layer.update()
        d = (index_tip() - target).length
        return d + 0.0001 * abs(ang[3]) + 0.0002 * max(0, -ang[0]), d
    cur = [a1, a2, a3, b1]; c0, dd = cost(cur)
    for step in (8, 4, 2, 1):
        improved = True
        while improved:
            improved = False
            for i in range(4):
                for sgn in (1, -1):
                    t = cur.copy(); t[i] = min(LIM[i][1], max(LIM[i][0], t[i] + sgn * step))
                    if t == cur: continue
                    c1, d1 = cost(t)
                    if c1 < c0 - 1e-6: cur, c0, dd, improved = t, c1, d1, True
    log(f"  índex al gallet{' (estirat)' if back else ''}: {cur[0]}°, {cur[1]}°, {cur[2]}°, abducció {cur[3]}° (a {dd*100:.1f} cm del gallet)")
    return tuple(cur)

def index_tip():
    """Punta del dit índex (on fa contacte amb el gallet), segons l'os que deforma la malla."""
    b = pb["DEF-f_index.03.R"] if "DEF-f_index.03.R" in pb else pb["f_index.03.R"]
    return b.head + (b.tail - b.head) * 0.8

def penetration(ids_list):
    """Quants vèrtexs de cada llista queden dins la pistola amb la pose actual."""
    dg = bpy.context.evaluated_depsgraph_get()
    be = body.evaluated_get(dg); me = be.to_mesh()
    if len(me.vertices) != len(body.data.vertices):
        be.to_mesh_clear(); return None
    bvh = BVHTree.FromObject(gun, dg)
    to_gun = gun.matrix_world.inverted() @ be.matrix_world
    def count(ids):
        n = 0
        for i in ids:
            p = to_gun @ me.vertices[i].co
            loc, nor, _, d = bvh.find_nearest(p, 0.08)
            if loc is not None and (p - loc).dot(nor) < -0.0005: n += 1
        return n
    res = [count(ids) for ids in ids_list]
    be.to_mesh_clear()
    return res

THUMB_SIDE = THUMB_WRAP = THUMB_LIFT = THUMB_PATH = None   # polze pel costat dret (agafar/deixar a la mesa) / rodejant l'arma
if CALIBRATE and body is not None and "thumb.01.R" in pb:
    GUN_BVH = BVHTree.FromPolygons([v.co for v in gun.data.vertices], [p.vertices[:] for p in gun.data.polygons])
    palm_ids, fing_ids, thumb_ids = hand_vertex_sets()
    log(f"calibratge: {len(palm_ids)} vèrtexs de palmell, {len(fing_ids)} de dits, {len(thumb_ids)} de polze")
    ok = bool(palm_ids and fing_ids)
    # 0) alçada de la mà: el nus de l'índex just darrere i per sota del gallet
    if "f_index.01.R" in pb:
        for _ in range(2):
            pose_hand(PALM_OFF, 15)
            kn = G_cur.inverted() @ pb["f_index.01.R"].head
            tgt = TRIGGER + Vector((0, -INDEX_BACK, -INDEX_DOWN))
            HAND_SHIFT += Vector((0, tgt.y - kn.y, tgt.z - kn.z))
        log(f"  mà desplaçada {tuple(round(v*100,1) for v in HAND_SHIFT)} cm (nus de l'índex a {tuple(round(v*100,1) for v in kn)} cm)")
    # 1) distància del palmell a l'empunyadura
    best_off = None
    for i in range(0, 13) if ok else []:
        off = gun_half_thick + 0.004 * i
        pose_hand(off, 15)
        r = penetration([palm_ids])
        if r is None: log("calibratge: malla amb nombre de vèrtexs diferent, s'omet"); ok = False; break
        log(f"  palmell a {off*100:.1f} cm -> dins: {r[0]}")
        if r[0] <= max(2, len(palm_ids) // 200):
            best_off = off + 0.003; break
    if best_off is not None: PALM_OFF = best_off
    elif ok: log("  cap distància neta: es manté la per defecte")
    # 2) polze: estirat pel costat dret (sobre la mesa, el costat esquerre toca la fusta) i
    #    rodejant l'empunyadura fins al costat esquerre (agafada real, mentre l'aixeca)
    if ok:
        pose_hand(PALM_OFF, 15)
        THUMB_SIDE = thumb_on_side()
        for rad in (0.007, 0.009, 0.011, 0.013, 0.015):
            pose_hand(PALM_OFF, 15)
            THUMB_WRAP = thumb_wrap(rad)
            pose_hand(PALM_OFF, 15, THUMB_WRAP)
            r = penetration([thumb_ids])
            log(f"  polze a {rad*100:.1f} cm de l'arma -> dins: {r[0]}")
            if r[0] <= 1: break
        pose_hand(PALM_OFF, 15)
        THUMB_LIFT = thumb_lifted()
        pose_hand(PALM_OFF, 15)
        THUMB_PATH = thumb_path(THUMB_SIDE, THUMB_LIFT, THUMB_WRAP)
        THUMB_Q = THUMB_WRAP
    # 3) tancament dels altres dits
    if ok:
        best_curl = None
        for c in range(85, 30, -5):
            pose_hand(PALM_OFF, c, THUMB_Q)
            r = penetration([fing_ids])
            log(f"  dits a {c}° -> dins: {r[0]}")
            if r[0] <= max(2, len(fing_ids) // 100):
                best_curl = c; break
        if best_curl is not None: GRIP_CURL = float(best_curl)
        else: log("  cap tancament net: es manté", GRIP_CURL)
    # 4) índex: la punta del dit sobre el gallet
    if ok and "f_index.01.R" in pb:
        pose_hand(PALM_OFF, GRIP_CURL, THUMB_Q)
        INDEX_HOLD = solve_index()
        INDEX_PULL = solve_index(TRIGGER_PULL)
    K = make_K(PALM_OFF); K_inv = K.inverted()
    set_fingers("R", 0); pb["hand_ik.R"].matrix = bones["hand_ik.R"].matrix_local
log(f"mà: palmell a {PALM_OFF*100:.1f} cm de l'empunyadura, dits a {GRIP_CURL:.0f}°, polze {'al costat' if THUMB_Q else 'per defecte'}")

def rot_about(G, axis_local, deg, offset=Vector()):
    M = G.copy(); R = G.to_3x3()
    q = Quaternion((R @ axis_local).normalized(), math.radians(deg))
    M3 = q.to_matrix() @ R
    M = M3.to_4x4(); M.translation = G.translation + R @ offset
    return M

def lerp_G(G1, G2, t, lift=0.0):
    q = G1.to_quaternion().slerp(G2.to_quaternion(), t)
    M = q.to_matrix().to_4x4()
    M.translation = G1.translation.lerp(G2.translation, t) + UP * lift
    return M

def shift(M, v):
    M = M.copy(); M.translation += v; return M

random.seed(7)
def tremble(G, k=1.0):
    ax = Vector((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-1, 1))).normalized()
    return rot_about(G, ax, 1.4 * k, Vector((random.uniform(-1, 1), 0, random.uniform(-1, 1))) * 0.003 * k)

RX = Vector((1, 0, 0))
G_shot = head_follow(G_aim, FRAME_SHOT)
fwdR = lambda G: (G.to_3x3() @ fwd_l)

def hang(f, k=1.0, swing=0.0):
    """Mà dreta penjant al costat de la cadira (k = 0..1: quant ha baixat)."""
    scene.frame_set(f); bpy.context.view_layer.update()
    S = eval_head("ORG-upper_arm.R")
    lo = S + RIGHT * 0.09 + FWD * (0.05 + swing) - UP * 0.86 * arm_len
    mid = S + RIGHT * 0.22 + FWD * 0.14 - UP * 0.30
    W = mid.lerp(lo, k)
    fwd = (-UP * (0.4 + 0.6 * k) + FWD * 0.35 * (1 - k) + RIGHT * 0.15).normalized()
    return basis(fwd, FWD, W)

G_rel = hang(HOLD_END, 0.55) @ K_inv            # la pistola encara a la mà, a mig caure
G_75 = shift(rot_about(G_shot, RX, RECOIL_DEG * 1.4, Vector((0, -0.12, 0.0))), -UP * 0.08 + RIGHT * 0.04)
hand_gun = {   # frame -> matriu de la pistola (la mà es calcula a partir d'ella)
    15: G_table, 17: G_table,
    25: shift(lerp_G(G_table, G_aim, 0.45, 0.15), FWD * 0.09 + RIGHT * 0.06),   # lluny de l'espatlla: si no, el colze es plega del tot
    33: shift(rot_about(G_aim, RX, 4), RIGHT * 0.08 + UP * 0.02),   # canó una mica amunt: amb -8° el canell es plegava sobre l'avantbraç
    37: shift(G_aim, RIGHT * 0.02),
    AIM_F: head_follow(G_aim, AIM_F),
    **{f: head_follow(tremble(G_aim, 0.8 + 1.4 * (f - AIM_F) / (FRAME_SHOT - AIM_F)), f)
       for f in range(AIM_F + 4, FRAME_SHOT - 1, 4)},
    FRAME_SHOT - 1: head_follow(G_aim, FRAME_SHOT - 1),
    FRAME_SHOT: G_shot,
    72: rot_about(G_shot, RX, RECOIL_DEG, Vector((0, -0.07, 0.05))),
    75: G_75,
    HOLD_END: G_rel,
}
hand_free = {  # frame -> matriu semàntica de la mà dreta quan no aguanta res
    1:   shift(G_table @ K, -fwdR(G_table) * 0.10 + UP * 0.015),
    6:   shift(G_table @ K, -fwdR(G_table) * 0.10 + UP * 0.018),
    10:  shift(G_table @ K, -fwdR(G_table) * 0.03 + UP * 0.07),
    84:  hang(84, 0.9),
    88:  hang(88, 1.0, 0.04),     # el braç es balanceja una mica
    94:  hang(94, 1.0, -0.02),
    101: hang(101, 1.0, 0.008),
    FRAME_END: hang(FRAME_END, 1.0),
}

FALL_A, FALL_B = 75, 82   # el pole del colze passa de davant (templa) a darrere (penjant)
POLE_AIM = {}             # frame -> pole de la mà dreta (relatiu al punt mig espatlla-canell) triat per best_pole

def pole_pos(S, W, side, f=1):
    out = RIGHT if side == "R" else LEFT
    base = (S + W) * 0.5 + out * 0.25 - UP * 0.30 - FWD * 0.10
    if side != "R": return base
    mid = (S + W) * 0.5
    hang_p = mid + RIGHT * 0.10 - FWD * 0.35            # braç penjant: colze enrere
    high = S + RIGHT * 0.32 + FWD * 0.30 - UP * 0.20     # mà a la templa: colze obert a la dreta i avall
    t = min(1.0, max(0.0, (W.z - S.z + 0.25) / 0.25))
    aim_p = base.lerp(high, t)
    if f in POLE_AIM: return mid + POLE_AIM[f]
    if f > FALL_A and FALL_A in POLE_AIM: aim_p = mid + POLE_AIM[FALL_A]
    if f <= FALL_A: return aim_p
    if f >= FALL_B: return hang_p
    # Transició: el pole gira per fora (per la dreta) en lloc de travessar el pla del braç;
    # si salta de davant a darrere el colze fa una tombarella i el braç es travessa.
    u = (f - FALL_A) / (FALL_B - FALL_A); u = u * u * (3 - 2 * u)
    o1, o2 = aim_p - mid, hang_p - mid
    q = o1.normalized().rotation_difference(o2.normalized())
    q = Quaternion().slerp(q, u)
    return mid + (q @ o1.normalized()) * (o1.length + (o2.length - o1.length) * u)

def elbow_pos(S, W, P):
    """Colze d'una cadena de dos ossos (espatlla S, canell W) al pla del pole P."""
    l1 = (rest_head("ORG-forearm.R") - rest_head("ORG-upper_arm.R")).length
    l2 = (rest_head("ORG-hand.R") - rest_head("ORG-forearm.R")).length
    d = min((W - S).length, l1 + l2 - 1e-4)
    ax = (W - S).normalized()
    a = (l1 * l1 - l2 * l2 + d * d) / (2 * d)
    h = math.sqrt(max(0.0, l1 * l1 - a * a))
    perp = (P - S) - ax * (P - S).dot(ax); perp.normalize()
    return S + ax * a + perp * h

def forearm_frame(f, W):
    """Sistema de l'avantbraç (X = colze -> canell, Y = eix de flexió del colze) amb el pole del frame f."""
    scene.frame_set(f); bpy.context.view_layer.update()
    S = eval_head("ORG-upper_arm.R")
    if (W - S).length > 0.97 * arm_len: W = S + (W - S).normalized() * 0.97 * arm_len
    E = elbow_pos(S, W, pole_pos(S, W, "R", f))
    return basis(W - E, (E - S).cross(W - E), W).to_3x3(), W

def limp(f, t, T0, T1, f0=75, f1=HOLD_END):
    """Braç mort entre el retrocés (T0) i la mà penjant (T1): el canell fa un arc per fora i la
    rotació de la mà es calcula respecte l'avantbraç, interpolant la del retrocés i la de penjar.
    (Interpolar-la en l'espai del món deixa la mà doblegada cap enrere sobre l'avantbraç.)"""
    F0, _ = forearm_frame(f0, T0.translation)
    F1, _ = forearm_frame(f1, T1.translation)
    L0 = (F0.inverted() @ T0.to_3x3()).to_quaternion()
    L1 = (F1.inverted() @ T1.to_3x3()).to_quaternion()
    if L0.dot(L1) < 0: L1.negate()
    W = T0.translation.lerp(T1.translation, t) + RIGHT * 0.10 * math.sin(math.pi * t)
    F, W = forearm_frame(f, W)
    M = (F @ L0.slerp(L1, t).to_matrix()).to_4x4()
    M.translation = W
    return M

def key_hand(side, f, T_sem):
    scene.frame_set(f); bpy.context.view_layer.update()
    set_matrix_and_key(f"hand_ik.{side}", ctrl_from_sem(side, T_sem), f)
    S = eval_head(f"ORG-upper_arm.{side}")
    pole = Matrix.Translation(pole_pos(S, T_sem.translation, side, f)) @ rest3(f"upper_arm_ik_target.{side}").to_4x4()
    set_matrix_and_key(f"upper_arm_ik_target.{side}", pole, f, rotate=False)

def best_pole(S, W, hand_fwd, ref, prev=None):
    """Pole que deixa l'avantbraç més alineat amb la mà (el canell doblegat cap enrere fa que la mà
    travessi l'avantbraç), sense que el colze entri al cap o al cos, ni pugi per sobre l'espatlla."""
    ax = (W - S).normalized()
    u = (ref - S) - ax * (ref - S).dot(ax); u.normalize()
    best = None
    for a in range(-100, 101, 4):
        P = S + Quaternion(ax, math.radians(a)) @ u * 0.4
        E = elbow_pos(S, W, P)
        cost = math.degrees((W - E).angle(hand_fwd))
        cost += 300 * max(0.0, 0.20 - (E - hc).length)            # cap
        cost += 300 * max(0.0, 0.10 - (E - S).dot(RIGHT))          # cos
        cost += 300 * max(0.0, (E - S).dot(UP) - 0.08)             # massa amunt
        if prev is not None: cost += 0.15 * math.degrees((P - S).angle(prev - S))   # continuïtat
        if best is None or cost < best[0]: best = (cost, P)
    return best[1]

keysR = {**{f: G @ K for f, G in hand_gun.items()}, **hand_free}
for f in sorted(keysR):
    key_hand("R", f, keysR[f])
# Colze de la fase amb la pistola: un pole a cada frame triat per best_pole.
prevP = None
for f in range(HOLD_START, FALL_A + 1):
    scene.frame_set(f); bpy.context.view_layer.update()
    S = eval_head("ORG-upper_arm.R"); W = eval_head("ORG-hand.R")
    hb = pb["ORG-hand.R"]; hand_fwd = (hb.tail - hb.head).normalized()
    P = best_pole(S, W, hand_fwd, pole_pos(S, W, "R", f), prevP); prevP = P
    POLE_AIM[f] = P - (S + W) * 0.5
    pole = Matrix.Translation(P) @ rest3("upper_arm_ik_target.R").to_4x4()
    set_matrix_and_key("upper_arm_ik_target.R", pole, f, rotate=False)
T_fall0, T_fall1 = G_75 @ K, G_rel @ K
for f in range(76, HOLD_END):                     # cau amb la gravetat: comença lent i accelera
    keysR[f] = limp(f, ((f - 75) / (HOLD_END - 75)) ** 1.4, T_fall0, T_fall1)
    key_hand("R", f, keysR[f])
for f in range(FALL_A + 1, FALL_B):               # pole a cada frame de la transició (interpolació lineal = travessa)
    if f in keysR: continue
    scene.frame_set(f); bpy.context.view_layer.update()
    S = eval_head("ORG-upper_arm.R")
    pole = Matrix.Translation(pole_pos(S, eval_head("ORG-hand.R"), "R", f)) @ rest3("upper_arm_ik_target.R").to_4x4()
    set_matrix_and_key("upper_arm_ik_target.R", pole, f, rotate=False)

# Mà esquerra: recolzada a la mesa; amb el tret salta i rellisca fins a la cuixa.
scene.frame_set(1); bpy.context.view_layer.update()
SL = eval_head("ORG-upper_arm.L")
WL = Vector((SL.x, SL.y, 0)) + FWD * 0.30 + RIGHT * 0.05; WL.z = table_z + 0.025
TL = basis(FWD * 0.85 + RIGHT * 0.5, RIGHT, WL)
W_lap = hip_c + LEFT * 0.13 + FWD * 0.24; W_lap.z = seat_hip_z + 0.11
T_lap = basis(FWD * 0.8 + RIGHT * 0.3 - UP * 0.5, RIGHT, W_lap)
for f, T in {1: TL, 15: shift(TL, -UP * 0.004), 50: shift(TL, -UP * 0.006 - FWD * 0.01),   # estreny la mesa
             FRAME_SHOT: TL, 72: shift(TL, UP * 0.02 - FWD * 0.02),
             78: shift(TL, -FWD * 0.10 + UP * 0.01), 81: shift(TL, -FWD * 0.16 - UP * 0.05 + LEFT * 0.05),   # més enrere el colze es plega del tot
             86: T_lap, FRAME_END: T_lap}.items():
    key_hand("L", f, T)

# ------------------------------------------------------ PAS 3: dits -------
GRIP = grip_fingers(GRIP_CURL); PULL = grip_fingers(GRIP_CURL, trigger=True)
# El polze rodeja l'arma quan ja no és a la mesa: transició suau en aixecar-la (18 -> 32),
# una clau cada 2 frames (THUMB_PATH).
THUMB_IN  = list(range(18, 18 + 2 * THUMB_STEPS, 2))
THUMB_WRAP_IN = THUMB_IN[-1]
for f, fing in {1: (12, 12, 5), 10: (0, 0, 0), 15: (25, 20, 12), 18: GRIP, FRAME_SHOT - 1: GRIP,
                FRAME_SHOT: PULL, 74: PULL, 78: GRIP, 82: (6, 6, 3), 88: (22, 20, 10),
                FRAME_END: (22, 20, 10)}.items():
    holding = HOLD_START < f <= HOLD_END
    idx = None
    if holding and INDEX_HOLD:
        idx = INDEX_PULL if FRAME_SHOT <= f <= 74 else INDEX_HOLD   # tret: estira el gallet
    tq = None
    if holding:
        tq = THUMB_WRAP if THUMB_WRAP_IN <= f else (THUMB_SIDE or THUMB_Q)
    set_fingers("R", *fing, key_frame=f, thumb_q=tq, index_angles=idx)
if THUMB_PATH:
    for f, qs in zip(THUMB_IN, THUMB_PATH):
        for j, q in zip((1, 2, 3), qs):
            set_rot(f"thumb.0{j}.R", q); key_rot(f"thumb.0{j}.R", f)
set_fingers("L", 12, 12, 5, key_frame=1)
set_fingers("L", 40, 35, 15, key_frame=50)      # tensió: estreny la vora de la mesa
set_fingers("L", 40, 35, 15, key_frame=FRAME_SHOT)
set_fingers("L", 22, 22, 10, key_frame=86)

# ------------------------------------------------ PAS 4: coure la pistola --
# Enganxada a la mà fins a HOLD_END; després cau (gravetat), rebota a terra i queda de costat.
SEM_ORG_R = SEM_REST["R"]; ORG_REST = bones["ORG-hand.R"].matrix_local
prev_q = None; worst = 0.0
GV_ = [v.co.copy() for v in gun.data.vertices][::7]
lowest = lambda G: min((G @ v).z for v in GV_)
fall = None
for f in range(1, FRAME_END + 1):
    scene.frame_set(f)
    if HOLD_START <= f <= HOLD_END:
        T_sem = pb["ORG-hand.R"].matrix @ ORG_REST.inverted() @ SEM_ORG_R
        G = T_sem @ K_inv
        if f in hand_gun: worst = max(worst, (G.translation - hand_gun[f].translation).length)
        if f == HOLD_END - 1: G_prev = G
    elif f < HOLD_START:
        G = G_table
    else:
        if fall is None:
            R0 = G_last.to_quaternion()
            b0 = G_last.to_3x3() @ Vector((0, 1, 0)); b0.z = 0
            b0 = Quaternion(UP, math.radians(-35)) @ b0.normalized()
            R1 = gun_frame(b0, UP.cross(b0), Vector()).to_quaternion()   # estirada de costat a terra
            if R1.dot(R0) < 0: R1.negate()
            fall = {"p": G_last.translation.copy(), "v": G_last.translation - G_prev.translation,
                    "t": 0, "bounces": 0}
        fall["t"] += 1
        fall["v"].z -= 9.8 / FPS ** 2
        fall["p"] += fall["v"]
        t = min(1.0, fall["t"] / 11); t = t * t * (3 - 2 * t)
        G = R0.slerp(R1, t).to_matrix().to_4x4(); G.translation = fall["p"]
        low = lowest(G)
        if low < 0:
            fall["p"].z -= low; G.translation = fall["p"]
            fall["v"] *= 0.35; fall["v"].z = abs(fall["v"].z) if fall["bounces"] < 1 else 0.0
            fall["bounces"] += 1
    G_last = G
    Mw = rig.matrix_world @ G
    loc, q, _ = Mw.decompose()
    if prev_q is not None and q.dot(prev_q) < 0: q.negate()
    prev_q = q
    gun.location = loc; gun.rotation_quaternion = q
    gun.keyframe_insert("location", frame=f); gun.keyframe_insert("rotation_quaternion", frame=f)
if gun.animation_data and gun.animation_data.action:
    gun.animation_data.action.name = "ANIM_Pistola_DispararSe"
log(f"error màxim IK mà dreta: {worst*100:.1f} cm; pistola a terra a z = {lowest(G_last)*100:.1f} cm")
scene.frame_set(FRAME_SHOT)
Gs = rig.matrix_world.inverted() @ gun.matrix_world
log(f"al tret, boca del canó a {((Gs @ MUZZLE) - temple).length*100:.1f} cm del punt de la templa mesurat")

# Fogonada: un esclat groc a la boca del canó, 2 frames.
import bmesh
me_f = bpy.data.meshes.new("ANIM_Fogonada"); bm = bmesh.new()
bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.035); bm.to_mesh(me_f); bm.free()
flash = bpy.data.objects.new("ANIM_Fogonada", me_f); col.objects.link(flash)
mat = bpy.data.materials.get("ANIM_Fogonada") or bpy.data.materials.new("ANIM_Fogonada")
mat.diffuse_color = (1.0, 0.75, 0.15, 1.0); me_f.materials.append(mat)
flash.parent = gun; flash.location = MUZZLE + Vector((0, 0.01, 0))
for f, sc in ((FRAME_SHOT - 1, 0.0), (FRAME_SHOT, 1.0), (FRAME_SHOT + 1, 1.6), (FRAME_SHOT + 2, 0.0)):
    flash.scale = (sc, sc * 1.4, sc) if sc else (0.0001,) * 3
    flash.keyframe_insert("scale", frame=f)

scene.timeline_markers.new("DISPAR", frame=FRAME_SHOT)

# ------------------------------------------ verificació: res no travessa ---
if CALIBRATE and body is not None and "f_index.03.R" in pb:
    idx_g = {g.index for g in body.vertex_groups if g.name.startswith("DEF-f_index") and g.name.endswith(".R")}
    idx_ids = [i for i in fing_ids if max(body.data.vertices[i].groups, key=lambda e: e.weight).group in idx_g]
    oth_ids = [i for i in fing_ids if i not in set(idx_ids)]
    log("verificació (vèrtexs dins l'arma: polze / índex / altres dits / palmell; punta de l'índex - gallet):")
    for f in sorted(set(range(HOLD_START + 3, HOLD_END - 4, 6)) | set(range(18, 31)) | {FRAME_SHOT, FRAME_SHOT + 2}):
        scene.frame_set(f)
        r = penetration([thumb_ids, idx_ids, oth_ids, palm_ids])
        Gw = rig.matrix_world.inverted() @ gun.matrix_world
        tip = index_tip()
        dg_ = bpy.context.evaluated_depsgraph_get(); be_ = body.evaluated_get(dg_); me_ = be_.to_mesh()
        tz = min((rig.matrix_world.inverted() @ be_.matrix_world @ me_.vertices[i].co).z for i in thumb_ids) - table_z
        be_.to_mesh_clear()
        log(f"  f{f:3d}: {r[0]:2d} / {r[1]:2d} / {r[2]:2d} / {r[3]:2d}   índex a {((Gw @ TRIGGER) - tip).length*100:.1f} cm"
            f"   polze {tz*100:+.1f} cm sobre la mesa")

# ------------------------------------------------------- ajudes d'escena ---
def box(name, center, size):
    me = bpy.data.meshes.new(name)
    hx, hy, hz = (v * 0.5 for v in size)
    vs = [(x, y, z) for x in (-hx, hx) for y in (-hy, hy) for z in (-hz, hz)]
    fs = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    me.from_pydata(vs, [], fs); ob = bpy.data.objects.new(name, me); col.objects.link(ob)
    rotm = Matrix((RIGHT, FWD, UP)).transposed().to_4x4()   # caixa alineada amb el personatge
    ob.matrix_world = rig.matrix_world @ (Matrix.Translation(center) @ rotm)
    return ob

tc = hip_c + FWD * (table_near + table_depth * 0.5); tc.z = table_z - 0.02
box("ANIM_Mesa", tc, (1.0, table_depth, 0.04))
sc = hip_c.copy(); sc.z = seat_hip_z - 0.12
box("ANIM_Cadira", sc - FWD * 0.05, (0.48, 0.45, 0.06))
bk = sc - FWD * 0.30; bk.z = seat_hip_z + 0.25
box("ANIM_Respatller", bk, (0.48, 0.04, 0.70))
box("ANIM_Terra", Vector((hip_c.x, hip_c.y, -0.01)) + FWD * 0.8, (4, 5, 0.02))

def camera(name, pos, target, lens):
    cd = bpy.data.cameras.new(name); cd.lens = lens
    ob = bpy.data.objects.new(name, cd); col.objects.link(ob)
    pw = rig.matrix_world @ pos; tw = rig.matrix_world @ target
    ob.location = pw; ob.rotation_euler = (tw - pw).to_track_quat('-Z', 'Y').to_euler()
    return ob

chest_pt = hip_c + UP * 0.45 + FWD * 0.15
cam_front = camera("ANIM_Cam_Jugador", player_eye, chest_pt, 32)
cam_side  = camera("ANIM_Cam_Lateral", hip_c + RIGHT * 2.0 + FWD * 0.7 + UP * 0.55, hip_c + FWD * 0.45 + UP * 0.40, 35)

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
    for cam, tag, frames in ((cam_front, "jugador", PREVIEW_FRAMES), (cam_side, "lateral", PREVIEW_FRAMES)):
        scene.camera = cam
        for f in frames:
            scene.frame_set(f)
            r.filepath = os.path.join(PREVIEW_DIR, f"{tag}_{f:03d}.png")
            bpy.ops.render.render(write_still=True)
    # Primers plans de la mà: càmeres que segueixen la pistola (espai pistola: X dreta, Y canó, Z amunt).
    cam_hand = camera("ANIM_Cam_Ma", Vector(), Vector((0, 1, 0)), 40)
    cam_hand.data.clip_start = 0.01
    HAND_VIEWS = {  # nom: (posició, objectiu, amunt)
        "ma_esquerra": ((-0.34, 0.05, 0.03), (0, 0.05, 0.03), (0, 0, 1)),   # costat esquerre: dits i índex
        "ma_dreta":    ((0.28, 0.16, -0.10), (0, 0.05, 0.03), (0, 0, 1)),   # costat dret, per sota l'avantbraç
        "ma_dalt":     ((0.0, 0.06, 0.34), (0, 0.06, 0.03), (0, 1, 0)),     # per dalt: polze
    }
    scene.camera = cam_hand
    for f in (21, AIM_F, 60, FRAME_SHOT):
        scene.frame_set(f)
        Mg_ = gun.matrix_world
        for tag, (p_, t_, u_) in HAND_VIEWS.items():
            pw, tw = Mg_ @ Vector(p_), Mg_ @ Vector(t_)
            zc = (pw - tw).normalized(); yc = Mg_.to_3x3() @ Vector(u_); yc = (yc - zc * yc.dot(zc)).normalized()
            cam_hand.matrix_world = Matrix.Translation(pw) @ Matrix((yc.cross(zc), yc, zc)).transposed().to_4x4()
            r.filepath = os.path.join(PREVIEW_DIR, f"{tag}_{f:03d}.png")
            bpy.ops.render.render(write_still=True)
    r.engine, r.resolution_x, r.resolution_y, r.resolution_percentage, r.filepath, scene.camera = old
    r.image_settings.file_format = old_fmt

# L'importador FBX canvia els fps de l'escena (la pistola ve a 24): es tornen a posar.
scene.render.fps, scene.render.fps_base = FPS, 1.0
scene.camera = cam_front          # Numpad 0 = vista del jugador
scene.frame_set(1)
with open(os.path.join(PREVIEW_DIR, "log.txt"), "w", encoding="utf-8") as fh:
    fh.write("\n".join(LOG))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Raul_dispararse.blend"), copy=True)
log("FET. Previews a", PREVIEW_DIR)
