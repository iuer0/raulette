# =============================================================================
#  Raül — animació "Fumar" (Lacetania Backshot Rollet)              Blender 5.x
# -----------------------------------------------------------------------------
#  El Raül fa servir el cigarret (recupera 1 vida). ASSEGUT tota l'estona.
#  Ús (sense finestra, camins absoluts):
#    flatpak run org.blender.Blender -b "$PWD/Raul_final.blend" -P "$PWD/raul_fumar.py"
#  Crea l'acció "Raul_Fumar" (30 fps), el cigarret i l'encenedor animats (ANIM_Cigarret*,
#  ANIM_Encenedor*), previews a Animacions/previews/fumar/ i desa una còpia a Animacions/Raul_fumar.blend
#  (no toca Raul_final.blend). És idempotent (esborra "ANIM_*" i l'acció abans de refer-ho).
#  El fum de debò el fa Unity amb partícules (event FUM); aquí n'hi ha unes bufades de previsualització
#  (ANIM_Fum_*, a la col·lecció d'ajudes: no s'exporten).
#
#  Fases (frames a 30 fps):
#    1-22     agafa el cigarret (mà dreta, entre l'índex i el cor) i l'encenedor (mà esquerra)
#    22-34    es posa el cigarret als llavis
#    34-42    acosta l'encenedor; 42 ENCENEDOR (flama)
#    48       ENCESA (la punta s'encén)
#    52-68    CALADA (la brasa brilla, el pit puja); 54-70 deixa l'encenedor a la mesa
#    70-78    aparta el cigarret (pose de fumador, al costat de la cara)
#    80-106   FUM: treu el fum mirant amunt, relaxat
#    106-120  mira el jugador
#    122-140  l'apaga a la mesa: APAGA (130), el gira; 140 el deixa (burilla) i torna al repòs
# =============================================================================

import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree

# ---------------------------------------------------------------- ajustos ---
ACTION_NAME = "Raul_Fumar"
FPS         = 30
FRAME_END   = 165
GRAB_C, GRAB_L = 16, 18                  # agafa el cigarret / l'encenedor
TAKE        = 12                         # frames en què l'objecte "s'acomoda" a la mà en agafar-lo
CIG_MOUTH   = 34                         # el cigarret arriba als llavis
LIGHT_IN, FLICK, ENCESA, FLAME_OFF = 40, 42, 48, 55
CALADA, CALADA_END = 52, 68
LIGHTER_DOWN, LIGHTER_REL = 70, 74       # deixa l'encenedor a la mesa
HOLD        = 78                         # pose de fumador
FUM         = 80                         # comença a treure el fum
STUB_PRE, APAGA, RELEASE_C = 124, 130, 140
SWITCH      = 108                        # passa el cigarret de la V a la pinça (per apagar-lo)
REST_END    = 152
CIG_R       = 0.0042                     # radi del cigarret (m)
FILTER_L, PAPER_L = 0.025, 0.059         # llargada del filtre i del paper (total 8.4 cm)
MOUTH_Z     = 1.761                      # alçada de la boca (llavis) amb el model dret (mirat a la textura)
RENDER_PREVIEWS = os.environ.get("FUMAR_PREVIEWS", "1") == "1"
PREVIEW_FRAMES  = [1, 12, 16, 22, 28, 34, 40, 42, 48, 56, 64, 70, 78, 86, 96, 106, 116, 124, 130, 136, 142, 165]

HERE = os.path.dirname(bpy.data.filepath) or os.path.expanduser("~")
PREVIEW_DIR = os.path.join(HERE, "previews", "fumar")
os.makedirs(PREVIEW_DIR, exist_ok=True)
LOG = []
def log(*a):
    s = " ".join(str(x) for x in a); LOG.append(s); print("[Fumar]", s)

scene = bpy.context.scene
rig   = bpy.data.objects["rig"]
pb    = rig.pose.bones
bones = rig.data.bones
body  = bpy.data.objects["Mesh"]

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
scene.timeline_markers.clear()
# FBX (Unity) no admet B-bones: ossos rectes, perquè el que es veu aquí sigui el que es veurà al joc.
for b in bones:
    if b.use_deform and b.bbone_segments > 1: b.bbone_segments = 1
rig.data.pose_position = 'POSE'

scene.render.fps = FPS
scene.frame_start, scene.frame_end = 1, FRAME_END
scene.frame_set(1)
bpy.context.view_layer.update()

col = bpy.data.collections.get("ANIM_Ajudes") or bpy.data.collections.new("ANIM_Ajudes")
if col.name not in scene.collection.children: scene.collection.children.link(col)
col_obj = bpy.data.collections.get("ANIM_Fumar") or bpy.data.collections.new("ANIM_Fumar")
if col_obj.name not in scene.collection.children: scene.collection.children.link(col_obj)

# ------------------------------------------------------------ utilitats ----
def rest_head(n): return bones[n].head_local.copy()
def rest_tail(n): return bones[n].tail_local.copy()
def rest3(n):     return bones[n].matrix_local.to_3x3()

def basis(fwd, side, origin):
    f = fwd.normalized()
    s = (side - f * side.dot(f)).normalized()
    c = f.cross(s)
    M = Matrix((f, s, c)).transposed().to_4x4()
    M.translation = origin
    return M

def frame3(X, Y, Z, o):
    M = Matrix((X, Y, Z)).transposed().to_4x4(); M.translation = o; return M

def frame_Y(Y, ref, o):
    """Matriu amb l'eix Y donat i l'X tan a prop de `ref` com es pugui."""
    Y = Y.normalized(); X = ref - Y * ref.dot(Y)
    if X.length < 1e-4: X = Vector((1, 0, 0)) - Y * Y.x
    X.normalize()
    return frame3(X, Y, X.cross(Y), o)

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

def rot_about(M, axis, deg):
    """Gira M al voltant d'un eix (món) que passa pel seu origen."""
    R = Matrix.Rotation(math.radians(deg), 3, axis.normalized())
    out = (R @ M.to_3x3()).to_4x4(); out.translation = M.translation.copy()
    return out

def ev(f):
    scene.frame_set(f); rig.update_tag(); bpy.context.view_layer.update()

def interp(table, f):
    """Valor interpolat (suau) d'una taula {frame: valor}."""
    ks = sorted(table)
    if f <= ks[0]: return table[ks[0]]
    if f >= ks[-1]: return table[ks[-1]]
    for a_, b_ in zip(ks, ks[1:]):
        if a_ <= f <= b_: return table[a_] + (table[b_] - table[a_]) * smooth((f - a_) / (b_ - a_))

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

def hand_rest_frame(side):
    w = rest_head(f"ORG-hand.{side}")
    fwd = rest_head(f"ORG-f_middle.01.{side}") - w
    thumb_side = rest_head(f"ORG-f_index.01.{side}") - rest_head(f"ORG-f_pinky.01.{side}")
    return basis(fwd, thumb_side, w), fwd.length
SEM_REST = {}; HAND_LEN = {}
for s in "LR": SEM_REST[s], HAND_LEN[s] = hand_rest_frame(s)
ORG_REST = {s: bones[f"ORG-hand.{s}"].matrix_local for s in "LR"}
def ctrl_from_sem(side, T_sem):
    return T_sem @ SEM_REST[side].inverted() @ bones[f"hand_ik.{side}"].matrix_local
def sem_eval(side):
    return pb[f"ORG-hand.{side}"].matrix @ ORG_REST[side].inverted() @ SEM_REST[side]
def palm_dir(side, T):
    """Normal del palmell (cap a fora del palmell) del sistema semàntic T."""
    c = T.col[2].to_3d().normalized()
    return -c if side == "R" else c

# Boca: punt de la cara (amb el model dret) a l'alçada MOUTH_Z, al centre; segueix l'os del cap.
_bvh = BVHTree.FromPolygons([body.matrix_world @ v.co for v in body.data.vertices], [p.vertices[:] for p in body.data.polygons])
_o = Vector((rest_head("ORG-spine.006").x, 0, MOUTH_Z)) + FWD * 0.8
_hit = _bvh.ray_cast(_o, -FWD)[0]
MOUTH_REST = _hit if _hit is not None else Vector((0, 0, MOUTH_Z)) + FWD * 0.17
HEAD_REST_INV = bones["ORG-spine.006"].matrix_local.inverted()
def head_M():
    return pb["ORG-spine.006"].matrix @ HEAD_REST_INV
def mouth(f):
    ev(f); H = head_M()
    return H @ MOUTH_REST, (H.to_3x3() @ FWD).normalized(), (H.to_3x3() @ UP).normalized()
log(f"boca (model dret): {tuple(round(v, 3) for v in MOUTH_REST)}")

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
    a = thigh_angle(s); splay = 6 if s == "L" else -6
    set_rot(f"thigh_fk.{s}", world_rot_local(f"thigh_fk.{s}", LEFT, a) @ world_rot_local(f"thigh_fk.{s}", UP, splay))
    key_rot(f"thigh_fk.{s}", 1)
    set_rot(f"shin_fk.{s}", world_rot_local(f"shin_fk.{s}", LEFT, -0.88 * a)); key_rot(f"shin_fk.{s}", 1)
    set_rot(f"foot_fk.{s}", world_rot_local(f"foot_fk.{s}", LEFT, -0.1 * a)); key_rot(f"foot_fk.{s}", 1)

# Pit: inclinació endavant (+) i gir cap a l'esquerra (+). Cap: mirar avall (+) i girar a l'esquerra (+).
CHEST = {1: (0, 0), 12: (6, -2), 22: (3, 0), 34: (4, 0), 44: (5, 1), 52: (2, 0), 66: (-3, 0), 78: (-3, -2),
         92: (1, -2), 106: (-2, 0), 118: (-2, 0), 126: (8, -5), 136: (9, -6), 150: (1, 0), 165: (-1, 0)}
HEAD  = {1: (4, 0), 8: (14, -5), 16: (16, -3), 26: (6, 0), 34: (6, 0), 40: (11, 3), 48: (10, 3),
         56: (4, 0), 66: (0, 0), 74: (-6, -8), 84: (-14, -12), 96: (-12, -10), 106: (-2, 0),
         114: (-3, 3), 122: (12, -6), 132: (18, -8), 140: (16, -6), 150: (2, 0), 165: (-3, 2)}
for f, (lean, yaw) in CHEST.items():
    set_rot("chest", world_rot_local("chest", LEFT, lean) @ world_rot_local("chest", UP, yaw)); key_rot("chest", f)
for f, (pitch, yaw) in HEAD.items():
    set_rot("head", world_rot_local("head", LEFT, pitch) @ world_rot_local("head", UP, yaw)); key_rot("head", f)
# respiració + calada (el pit s'omple) + bufada (es buida)
BREATH = {1: 0.0, CALADA: 0.0, CALADA_END: 0.022, 76: 0.020, FUM: 0.018, 100: -0.012, 110: 0.0, 165: 0.0}
for f in sorted(set(range(1, FRAME_END + 1, 6)) | set(BREATH)):
    br = 0.004 * math.sin(f / FPS * 2 * math.pi * 0.45) + interp(BREATH, f)
    pb["torso"].location = torso_loc + rest3("torso").inverted() @ Vector((0, 0, br)); key_loc("torso", f)
rig.animation_data.action.name = ACTION_NAME

# ----------------------------------------------------------- materials -----
def mat(name, color, emission=None, strength=0.0, rough=0.5, metal=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bs = m.node_tree.nodes.get("Principled BSDF")
    bs.inputs["Base Color"].default_value = (*color, 1)
    bs.inputs["Roughness"].default_value = rough
    bs.inputs["Metallic"].default_value = metal
    if emission is not None:
        key = "Emission Color" if "Emission Color" in bs.inputs else "Emission"
        bs.inputs[key].default_value = (*emission, 1)
        bs.inputs["Emission Strength"].default_value = strength
    m.diffuse_color = (*color, 1)
    return m

M_FILTRE = mat("Cigarret_Filtre", (0.62, 0.36, 0.14), rough=0.7)
M_PAPER  = mat("Cigarret_Paper", (0.92, 0.91, 0.88), rough=0.8)
M_BRASA  = mat("Cigarret_Brasa", (0.35, 0.05, 0.0), emission=(1.0, 0.28, 0.03), strength=12.0)
M_COS    = mat("Encenedor_Cos", (0.55, 0.03, 0.03), rough=0.35)
M_METALL = mat("Encenedor_Metall", (0.7, 0.7, 0.72), rough=0.3, metal=1.0)
M_FLAMA  = mat("Encenedor_Flama", (1.0, 0.6, 0.1), emission=(1.0, 0.55, 0.12), strength=25.0)
M_FUM    = mat("Fum_previsualitzacio", (0.8, 0.8, 0.8), rough=1.0)
M_FUM.node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = 0.22
try: M_FUM.surface_render_method = 'BLENDED'
except Exception: M_FUM.blend_method = 'BLEND'
M_FUM.diffuse_color = (0.8, 0.8, 0.8, 0.22)

def mesh_obj(name, build, materials, collection):
    me = bpy.data.meshes.new(name); bm = bmesh.new()
    build(bm); bm.to_mesh(me); bm.free()
    for m in materials: me.materials.append(m)
    ob = bpy.data.objects.new(name, me); collection.objects.link(ob)
    ob.rotation_mode = 'QUATERNION'
    for p in me.polygons: p.use_smooth = True
    return ob

def cyl_y(bm, r, y0, y1, seg=16, mat_index=0):
    """Cilindre al llarg de Y (de y0 a y1)."""
    res = bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=y1 - y0)
    M = Matrix.Translation((0, (y0 + y1) / 2, 0)) @ Matrix.Rotation(math.radians(-90), 4, 'X')
    bmesh.ops.transform(bm, matrix=M, verts=res["verts"])
    for f_ in {f_ for v in res["verts"] for f_ in v.link_faces}: f_.material_index = mat_index

def box(bm, size, center, mat_index=0):
    res = bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.transform(bm, matrix=Matrix.Translation(center) @ Matrix.Diagonal((*size, 1)), verts=res["verts"])
    for f_ in {f_ for v in res["verts"] for f_ in v.link_faces}: f_.material_index = mat_index

# Cigarret: origen a l'extrem del filtre, Y cap a la punta. El paper (origen al començament) s'escurça
# escalant Y (es consumeix); la brasa es posa al final del paper i s'escala per "brillar".
cig    = mesh_obj("ANIM_Cigarret", lambda bm: cyl_y(bm, CIG_R, 0, FILTER_L), [M_FILTRE], col_obj)
paper  = mesh_obj("ANIM_Cigarret_Paper", lambda bm: cyl_y(bm, CIG_R * 0.995, 0, PAPER_L), [M_PAPER], col_obj)
brasa  = mesh_obj("ANIM_Cigarret_Brasa", lambda bm: cyl_y(bm, CIG_R * 1.02, -0.002, 0.003), [M_BRASA], col_obj)
CIG_LEN = FILTER_L + PAPER_L
# Encenedor (tipus "clipper"): origen a la base, Z amunt, Y = cara de la roda. Flama: con, origen a la base.
LW, LD, LH = 0.025, 0.012, 0.070
def build_lighter(bm):
    box(bm, (LW, LD, LH), (0, 0, LH / 2), 0)
    box(bm, (LW * 0.96, LD * 0.9, 0.008), (0, 0, LH + 0.004), 1)
    res = bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=0.0045, radius2=0.0045, depth=0.006)
    bmesh.ops.transform(bm, matrix=Matrix.Translation((0.004, 0, LH + 0.009)) @ Matrix.Rotation(math.radians(90), 4, 'Y'), verts=res["verts"])
    for f_ in {f_ for v in res["verts"] for f_ in v.link_faces}: f_.material_index = 1
lighter = mesh_obj("ANIM_Encenedor", build_lighter, [M_COS, M_METALL], col_obj)
LIGHTER_TOP = Vector((-0.005, 0, LH + 0.008))
def build_flame(bm):
    res = bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.0055, radius2=0.0, depth=0.028)
    bmesh.ops.transform(bm, matrix=Matrix.Translation((0, 0, 0.014)), verts=res["verts"])
flame = mesh_obj("ANIM_Encenedor_Flama", build_flame, [M_FLAMA], col_obj)

# ------------------------------------------------------------- dits --------
FINGERS = ["thumb", "f_index", "f_middle", "f_ring", "f_pinky"]
def curl_sign(chain):
    side = chain[-1]
    palm = -SEM_REST[side].col[2].to_3d() if side == "R" else SEM_REST[side].col[2].to_3d()
    return 1 if rest3(chain.replace(".01.", ".02.")).col[2].dot(palm) > 0 else -1
SIGN = {(fn, s_): curl_sign(f"{fn}.01.{s_}") for s_ in "LR" for fn in FINGERS
        if f"{fn}.01.{s_}" in pb and f"{fn}.02.{s_}" in pb}

def set_hand(s, curls, abd=None, key_frame=None):
    """curls: {dit: graus} (falta = 0); abd: {dit: graus d'abducció del primer falange}."""
    for fn in FINGERS:
        if (fn, s) not in SIGN: continue
        c = curls.get(fn, 0.0)
        for ji, (j, k) in enumerate(((".01.", 0.8), (".02.", 1.0), (".03.", 0.7))):
            n = f"{fn}{j}{s}"
            if n not in pb: continue
            q = Quaternion(Vector((1, 0, 0)), math.radians(SIGN[(fn, s)] * c * k))
            if ji == 0 and abd and fn in abd: q = Quaternion(Vector((0, 0, 1)), math.radians(abd[fn])) @ q
            set_rot(n, q)
            if key_frame is not None: key_rot(n, key_frame)

def uniform(c, thumb=None):
    d = {fn: c for fn in FINGERS}; d["thumb"] = c * 0.4 if thumb is None else thumb; return d

# --------------------------------------------- mans: posar i fer claus -----
def pole_pos(S_, W, side):
    out = RIGHT if side == "R" else LEFT
    return (S_ + W) * 0.5 + out * 0.28 - UP * 0.30 - FWD * 0.10
def key_hand(side, f, T_sem):
    ev(f)
    set_matrix_and_key(f"hand_ik.{side}", ctrl_from_sem(side, T_sem), f)
    S_ = pb[f"ORG-upper_arm.{side}"].head.copy()
    pole = Matrix.Translation(pole_pos(S_, T_sem.translation, side)) @ rest3(f"upper_arm_ik_target.{side}").to_4x4()
    set_matrix_and_key(f"upper_arm_ik_target.{side}", pole, f, rotate=False)
def table_hand(side, S_, inward=0.05, fwd=0.30, up=0.025, tilt=0.0):
    inn = RIGHT if side == "L" else LEFT
    W = Vector((S_.x, S_.y, 0)) + FWD * fwd + inn * inward; W.z = table_z + up
    return basis(FWD * 0.85 + inn * 0.5 - UP * tilt, inn, W)
ev(1)
SL = pb["ORG-upper_arm.L"].head.copy(); SR = pb["ORG-upper_arm.R"].head.copy()
TL = table_hand("L", SL); TR = table_hand("R", SR)

# --------------------------------- agafades (calibrades amb el rig avaluat) -
def verts_of(prefixes, side):
    gs = {g.index for g in body.vertex_groups if g.name.endswith("." + side) and g.name.startswith(prefixes)}
    out = []
    for v in body.data.vertices:
        b_ = max(v.groups, key=lambda e: e.weight, default=None)
        if b_ is not None and b_.weight >= 0.3 and b_.group in gs: out.append(v.index)
    return out
IDX_MID_R = verts_of(("DEF-f_index", "DEF-f_middle"), "R")
HAND_L    = verts_of(("DEF-f_", "DEF-thumb", "DEF-hand", "DEF-palm"), "L")
def eval_verts(ids):
    dg = bpy.context.evaluated_depsgraph_get(); be = body.evaluated_get(dg); me = be.to_mesh()
    pts = [be.matrix_world @ me.vertices[i].co for i in ids]
    be.to_mesh_clear(); return pts
def def_seg(n):
    b_ = pb["DEF-" + n] if "DEF-" + n in pb else pb[n]
    return b_.head.copy(), b_.tail.copy()

# a) cigarret entre l'índex i el cor (mà dreta): l'eix travessa la mà (filtre pel costat del palmell)
V_CURL = {"f_index": 12, "f_middle": 12, "f_ring": 62, "f_pinky": 66, "thumb": 22}
def v_cig(abd_deg):
    """Pose els dits en V i torna (K, vèrtexs de l'índex/cor dins el cigarret)."""
    set_hand("R", V_CURL, {"f_index": abd_deg, "f_middle": -abd_deg}); ev(1)
    T = sem_eval("R"); pal = palm_dir("R", T)
    pts = []
    for n in ("f_index.02.R", "f_middle.02.R"):
        h, t = def_seg(n); pts.append(h.lerp(t, 0.80))
    P = (pts[0] + pts[1]) * 0.5
    Y = -pal                                                    # filtre al palmell, punta pel dors
    C = frame_Y(Y, T.col[0].to_3d(), P - Y * 0.014)
    inside = 0
    for p in eval_verts(IDX_MID_R):
        q = C.inverted() @ p
        if -0.002 < q.y < CIG_LEN and math.hypot(q.x, q.z) < CIG_R + 0.0005: inside += 1
    return T.inverted() @ C, inside, (pts[0] - pts[1]).length
best = None
for sg in (1, -1):
    for a_ in range(0, 22, 2):
        K_, n_, gap_ = v_cig(sg * a_)
        cost = n_ + 0.02 * a_
        if best is None or cost < best[0]: best = (cost, sg * a_, K_, n_, gap_)
V_ABD = {"f_index": best[1], "f_middle": -best[1]}
K_CIG = best[2]
log(f"cigarret entre els dits: abducció {best[1]}°, separació dels nusos {best[4]*100:.1f} cm, vèrtexs dins {best[3]}")

# a2) pinça (polze + índex) pel filtre, la punta en la direcció dels dits: per apagar-lo
P_CURL = {"f_index": 34, "f_middle": 55, "f_ring": 62, "f_pinky": 66, "thumb": 0}
def get_rot(bone):
    b = pb[bone]
    if b.rotation_mode == 'QUATERNION': return b.rotation_quaternion.copy()
    if b.rotation_mode == 'AXIS_ANGLE':
        a_ = b.rotation_axis_angle; return Quaternion(Vector(a_[1:]), a_[0])
    return b.rotation_euler.to_quaternion()
def aim_bone(n, d, iters=6):
    """Gira el bone n fins que el DEF que deforma la malla apunta cap a d (les .02/.03 copien la X de l'anterior)."""
    for _ in range(iters):
        b_ = pb["DEF-" + n] if "DEF-" + n in pb else pb[n]
        r = (b_.tail - b_.head).normalized().rotation_difference(d.normalized())
        if r.angle < 0.002: break
        R = pb[n].matrix.to_3x3()
        set_rot(n, get_rot(n) @ (R.inverted() @ r.to_matrix() @ R).to_quaternion())
        rig.update_tag(); bpy.context.view_layer.update()
THUMB = [f"thumb.0{i}.R" for i in (1, 2, 3)]
def pinch_cig(idx):
    c_ = dict(P_CURL); c_["f_index"] = idx
    set_hand("R", c_); ev(1)
    T = sem_eval("R")
    tgt = def_seg("f_index.03.R")[1] + T.col[1].to_3d().normalized() * 0.004
    for _ in range(4):
        for n in THUMB: aim_bone(n, tgt - def_seg(n)[0])
    a_ = def_seg("thumb.03.R")[1]; b_ = def_seg("f_index.03.R")[1]
    P = (a_ + b_) * 0.5
    Y = (def_seg("f_index.03.R")[1] - def_seg("f_index.02.R")[0]).normalized()
    C = frame_Y(Y, palm_dir("R", T), P - Y * 0.010)
    return T.inverted() @ C, (a_ - b_).length, tuple(get_rot(n) for n in THUMB)
best = min(((idx,) + pinch_cig(idx) for idx in range(20, 76, 6)), key=lambda r: r[2])
P_CURL["f_index"] = best[0]
K_PINCH, _d, THUMB_PINCH = pinch_cig(best[0])
log(f"pinça: índex tancat {best[0]}°")
best = (None, _d, 0)
log(f"pinça pel filtre: polze-índex a {best[1]*100:.1f} cm")

# b) encenedor al puny (mà esquerra): l'eix llarg cap al polze, la roda a sota del polze
L_GRIP = {"f_index": 72, "f_middle": 76, "f_ring": 78, "f_pinky": 78, "thumb": 32}
def l_grip(off_palm, off_f):
    set_hand("L", L_GRIP); ev(1)
    T = sem_eval("L"); pal = palm_dir("L", T); s_ = T.col[1].to_3d().normalized(); f_ = T.col[0].to_3d().normalized()
    center = T.translation + f_ * (off_f * HAND_LEN["L"]) + pal * off_palm
    Z = s_; Yv = -pal
    Xv = Yv.cross(Z).normalized(); Yv = Z.cross(Xv)
    C = frame3(Xv, Yv, Z, center - Z * (LH * 0.42))
    Ci = C.inverted(); n = 0
    for p in eval_verts(HAND_L):
        q = Ci @ p
        if abs(q.x) < LW / 2 and abs(q.y) < LD / 2 and 0 < q.z < LH: n += 1
    return T.inverted() @ C, n
best = None
for op in (0.010, 0.014, 0.018, 0.022, 0.026, 0.030):
    for of in (0.45, 0.55, 0.65):
        K_, n_ = l_grip(op, of)
        cost = n_ + 20 * abs(op - 0.016)
        if best is None or cost < best[0]: best = (cost, op, of, K_, n_)
K_LIG = best[3]
log(f"encenedor al puny: palmell {best[1]*100:.1f} cm, al llarg {best[2]:.2f}, vèrtexs de la mà dins {best[4]}")
set_hand("R", {}); set_hand("L", {}); ev(1)

# ---------------------------------------------------- poses dels objectes --
burn = lambda f: interp({1: 1.0, ENCESA: 1.0, CALADA_END: 0.66, STUB_PRE: 0.58, APAGA: 0.56, RELEASE_C: 0.48}, f)
def cig_len(f): return FILTER_L + PAPER_L * burn(f)

P_CIG = hip_c + FWD * 0.40 + RIGHT * 0.13
C_CIG_TABLE = frame_Y(FWD * 0.35 + LEFT * 0.94, FWD, Vector((P_CIG.x, P_CIG.y, table_z + CIG_R)) - (FWD * 0.35 + LEFT * 0.94).normalized() * 0.04)
P_LIG = hip_c + FWD * 0.40 + LEFT * 0.16
def lighter_lying(P, Z):
    Z = Z.normalized(); Yv = UP.copy(); Xv = Yv.cross(Z)
    return frame3(Xv, Yv, Z, Vector((P.x, P.y, table_z + LD / 2)) - Z * (LH / 2))
C_LIG_TABLE  = lighter_lying(P_LIG, RIGHT * 0.9 + FWD * 0.3)
def lighter_standing(P, front):
    Z = UP.copy(); Yv = (front - Z * front.dot(Z)).normalized(); Xv = Yv.cross(Z)
    return frame3(Xv, Yv, Z, Vector((P.x, P.y, table_z)))
C_LIG_TABLE2 = None                       # dret a la mesa: es calcula amb l'orientació que porta a la mà

def best_roll(Y, origin, K, desired):
    """De totes les rotacions de l'objecte sobre l'eix Y, la que deixa els dits de la mà més a prop de `desired`."""
    Ki = K.inverted(); best = None
    for deg in range(0, 360, 6):
        ref = Matrix.Rotation(math.radians(deg), 3, Y.normalized()) @ (Vector((0, 0, 1)) if abs(Y.normalized().z) < 0.9 else Vector((1, 0, 0)))
        C = frame_Y(Y, ref, origin)
        sc_ = (C @ Ki).col[0].to_3d().normalized().dot(desired.normalized())
        if best is None or sc_ > best[0]: best = (sc_, C)
    return best[1]

def C_mouth(f):
    """Cigarret als llavis: el filtre 6 mm dins la boca, una mica avall i cap a fora."""
    m, fwd_, up_ = mouth(f)
    left_ = up_.cross(fwd_).normalized()
    Y = (Quaternion(left_, math.radians(-14)) @ fwd_)              # cap avall
    Y = Quaternion(up_, math.radians(-6)) @ Y                      # una mica cap a la seva dreta
    return best_roll(Y, m - fwd_ * 0.006, K_CIG, up_ * 0.92 + (-left_) * 0.25 - fwd_ * 0.15)

def tip_w(C, f): return C @ Vector((0, cig_len(f), 0))

# --------------------------------------------------------- claus de la mà dreta
KC_inv = K_CIG.inverted()
def hand_from_cig(C): return C @ KC_inv
T_grabC = basis(FWD * 0.80 + LEFT * 0.55, LEFT, P_CIG - (FWD * 0.80 + LEFT * 0.55).normalized() * (0.55 * HAND_LEN["R"]) + UP * 0.035)
Cm = C_mouth(CIG_MOUTH)
keysR = {1: TR, 8: TR, GRAB_C - 4: shift(T_grabC, UP * 0.05), GRAB_C: T_grabC,
         GRAB_C + 6: shift(lerp_M(T_grabC, hand_from_cig(Cm), 0.25), UP * 0.07),
         GRAB_C + 12: shift(lerp_M(T_grabC, hand_from_cig(Cm), 0.65), UP * 0.06)}
for f in range(CIG_MOUTH, CALADA_END + 1, 4):
    keysR[f] = hand_from_cig(C_mouth(f))
keysR[CALADA_END] = hand_from_cig(C_mouth(CALADA_END))
# pose de fumador: el cigarret al costat de la cara, amunt i cap a fora
m_, fwd_, up_ = mouth(HOLD)
C_hold = best_roll(UP * 0.60 + FWD * 0.60 + RIGHT * 0.20, m_ + RIGHT * 0.11 - UP * 0.19 + FWD * 0.15, K_CIG, UP * 0.9 + LEFT * 0.2)
keysR.update({HOLD: hand_from_cig(C_hold), 92: hand_from_cig(shift(C_hold, UP * 0.006 + RIGHT * 0.004)),
              106: hand_from_cig(shift(C_hold, -UP * 0.004)), 110: hand_from_cig(C_hold)})
# apagar-lo a la mesa
P_ASH = hip_c + FWD * 0.44 + RIGHT * 0.09; P_ASH.z = table_z + CIG_R
Y_STUB = (FWD * 0.42 - UP * 0.88 + RIGHT * 0.12).normalized()
KP_inv = K_PINCH.inverted()
def C_stub(f, twist=0.0, press=0.0):
    C = best_roll(Y_STUB, P_ASH - Y_STUB * (cig_len(f) - press), K_PINCH, FWD * 0.5 - UP * 0.7 + LEFT * 0.1)
    return rot_about(C, Y_STUB, twist) if twist else C
hp = lambda C: C @ KP_inv
keysR.update({STUB_PRE: hp(shift(C_stub(STUB_PRE), UP * 0.05)), APAGA: hp(C_stub(APAGA)),
              APAGA + 4: hp(C_stub(APAGA + 4, 22, 0.003)), APAGA + 8: hp(C_stub(APAGA + 8, -18, 0.005)),
              RELEASE_C: hp(C_stub(RELEASE_C, -10, 0.006))})
T_rel = keysR[RELEASE_C]
keysR.update({RELEASE_C + 4: shift(T_rel, UP * 0.05 - T_rel.col[0].to_3d().normalized() * 0.03), REST_END: TR, FRAME_END: TR})
for f in sorted(keysR): key_hand("R", f, keysR[f])

# --------------------------------------------------------- claus de la mà esquerra
KL_inv = K_LIG.inverted()
def hand_from_lig(C): return C @ KL_inv
def C_light(f):
    """Encenedor dret sota la punta del cigarret (la flama la toca)."""
    ev(f)
    Cc = sem_eval("R") @ K_CIG
    tip = tip_w(Cc, f)
    Z = (UP * 0.95 + (Cc.col[1].to_3d() * -1) * 0.15).normalized()
    origin = tip - Z * (LIGHTER_TOP.z + 0.020) - (Matrix.Identity(3) @ Vector((LIGHTER_TOP.x, 0, 0)))
    # rotació sobre l'eix: els dits cap al centre (la mà ve de l'esquerra)
    Ki = K_LIG.inverted(); best = None
    for deg in range(0, 360, 10):
        ref = Matrix.Rotation(math.radians(deg), 3, Z) @ FWD
        Xv = (ref - Z * ref.dot(Z)).normalized(); Yv = Z.cross(Xv)
        C = frame3(Xv, Yv, Z, origin)
        sc_ = (C @ Ki).col[0].to_3d().normalized().dot((RIGHT * 0.75 + UP * 0.35 + FWD * 0.2).normalized())
        if best is None or sc_ > best[0]: best = (sc_, C)
    return best[1]
fwdL = lambda T: T.col[0].to_3d().normalized()
T_grabL = hand_from_lig(C_LIG_TABLE)
keysL = {1: TL, 10: TL, GRAB_L - 4: shift(T_grabL, UP * 0.05), GRAB_L: T_grabL}
for f in sorted(keysL): key_hand("L", f, keysL[f])
CL_in = C_light(LIGHT_IN)
keysL2 = {GRAB_L + 10: shift(lerp_M(T_grabL, hand_from_lig(CL_in), 0.5), UP * 0.06),
          LIGHT_IN - 4: hand_from_lig(shift(CL_in, -UP * 0.05 + LEFT * 0.03))}
for f in range(LIGHT_IN, FLAME_OFF + 1, 3):
    keysL2[f] = hand_from_lig(C_light(f))
keysL2[FLAME_OFF + 4] = hand_from_lig(shift(C_light(FLAME_OFF), -UP * 0.07 + LEFT * 0.04))
Cf = C_light(FLAME_OFF)
C_LIG_TABLE2 = lighter_standing(P_LIG + FWD * 0.04 + RIGHT * 0.04, Cf.col[1].to_3d())
T_downL = hand_from_lig(C_LIG_TABLE2)
keysL2.update({LIGHTER_DOWN - 4: shift(T_downL, UP * 0.05), LIGHTER_DOWN: T_downL, LIGHTER_REL: T_downL,
               LIGHTER_REL + 4: shift(T_downL, UP * 0.04), LIGHTER_REL + 12: TL, FRAME_END: TL})
for f in sorted(keysL2): key_hand("L", f, keysL2[f])

# --------------------------------------------------------- dits --------------
V = dict(V_CURL)
PINCH_FRAMES = (STUB_PRE, RELEASE_C)
for f, (crl, abd) in {1: (uniform(12), None), 8: (uniform(12), None), GRAB_C - 4: (uniform(0), None),
                      GRAB_C: (uniform(8), V_ABD), GRAB_C + 3: (V, V_ABD), SWITCH: (V, V_ABD),
                      STUB_PRE: (P_CURL, None), RELEASE_C: (P_CURL, None),
                      RELEASE_C + 3: (uniform(4), None), REST_END: (uniform(12), None), FRAME_END: (uniform(12), None)}.items():
    set_hand("R", crl, abd, key_frame=f)
    if f in PINCH_FRAMES:
        for n, q in zip(THUMB, THUMB_PINCH): set_rot(n, q); key_rot(n, f)
LG_FLICK = dict(L_GRIP); LG_FLICK["thumb"] = 62
for f, crl in {1: uniform(12), 10: uniform(12), GRAB_L - 4: uniform(0), GRAB_L + 2: L_GRIP,
               FLICK - 2: L_GRIP, FLICK: LG_FLICK, FLICK + 3: L_GRIP, LIGHTER_REL: L_GRIP,
               LIGHTER_REL + 3: uniform(4), LIGHTER_REL + 12: uniform(12), FRAME_END: uniform(12)}.items():
    set_hand("L", crl, key_frame=f)

# --------------------------------------------- PAS 4: coure els objectes -----
def held_cig(f):
    ev(f); T = sem_eval("R")
    if f <= SWITCH: return T @ K_CIG
    if f >= STUB_PRE: return T @ K_PINCH
    return T @ lerp_M(K_CIG, K_PINCH, smooth((f - SWITCH) / (STUB_PRE - SWITCH)))   # relatiu a la mà: sense voltes
def held_lig(f): ev(f); return sem_eval("L") @ K_LIG
# En agafar-los, l'objecte s'acomoda a la mà interpolant la seva posició RELATIVA a la mà (de com era a la
# mesa a l'agafada): interpolar en coordenades del món feia una volta de cop quan el gir passava de 180°.
ev(GRAB_C); REL_C0 = sem_eval("R").inverted() @ C_CIG_TABLE
ev(GRAB_L); REL_L0 = sem_eval("L").inverted() @ C_LIG_TABLE
# burilla: el cigarret, tal com el deixa anar, cau estirat pivotant sobre la punta (el gir mínim)
BUTT_FALL = 9
_Cr = held_cig(RELEASE_C); _Y = _Cr.col[1].to_3d().normalized()
_Yf = Vector((_Y.x, _Y.y, 0)).normalized()
_R = _Y.rotation_difference(_Yf).to_matrix()
_tip = tip_w(_Cr, RELEASE_C); _tip.z = table_z + CIG_R
C_BUTT = (_R @ _Cr.to_3x3()).to_4x4(); C_BUTT.translation = _tip - _Yf * cig_len(FRAME_END)

def C_cig(f):
    if f < GRAB_C: return C_CIG_TABLE
    if f < GRAB_C + TAKE: ev(f); return sem_eval("R") @ lerp_M(REL_C0, K_CIG, smooth((f - GRAB_C) / TAKE))
    if f <= RELEASE_C: return held_cig(f)
    if f < RELEASE_C + BUTT_FALL: return lerp_M(held_cig(RELEASE_C), C_BUTT, smooth((f - RELEASE_C) / BUTT_FALL))
    return C_BUTT
def C_lig(f):
    if f < GRAB_L: return C_LIG_TABLE
    if f < GRAB_L + TAKE: ev(f); return sem_eval("L") @ lerp_M(REL_L0, K_LIG, smooth((f - GRAB_L) / TAKE))
    if f <= LIGHTER_DOWN: return held_lig(f)
    if f < LIGHTER_REL: return lerp_M(held_lig(LIGHTER_DOWN), C_LIG_TABLE2, smooth((f - LIGHTER_DOWN) / (LIGHTER_REL - LIGHTER_DOWN)))
    return C_LIG_TABLE2

EMBER = {1: 0.0, ENCESA - 1: 0.0, ENCESA: 1.35, ENCESA + 3: 1.0, CALADA: 1.0, CALADA + 4: 1.45, CALADA_END: 1.4,
         CALADA_END + 4: 1.0, APAGA: 0.95, APAGA + 4: 0.25, APAGA + 6: 0.0, FRAME_END: 0.0}
def ember_s(f):
    if f < ENCESA: return 0.0
    if f > APAGA + 6: return 0.0
    return max(0.0, interp(EMBER, f) * (1 + 0.06 * math.sin(f * 2.3)))
random.seed(3)
def flame_s(f):
    if f < FLICK or f > FLAME_OFF: return 0.0
    base = 1.25 if f == FLICK else 1.0
    return base * (0.9 + 0.2 * random.random())

prev_q = {}
def key_obj(o, Mw, f, scale=(1, 1, 1)):
    loc, q, _ = (rig.matrix_world @ Mw).decompose()
    if o.name in prev_q and q.dot(prev_q[o.name]) < 0: q.negate()
    prev_q[o.name] = q
    o.location = loc; o.rotation_quaternion = q; o.scale = scale
    for path in ("location", "rotation_quaternion", "scale"): o.keyframe_insert(path, frame=f)

for f in range(1, FRAME_END + 1):
    C = C_cig(f); L = C_lig(f)
    b_ = burn(f)
    key_obj(cig, C, f)
    key_obj(paper, C @ Matrix.Translation((0, FILTER_L, 0)), f, (1, b_, 1))
    es = ember_s(f)
    key_obj(brasa, C @ Matrix.Translation((0, FILTER_L + PAPER_L * b_, 0)), f, (es, es, es) if es > 0 else (0.001, 0.001, 0.001))
    key_obj(lighter, L, f)
    fs = flame_s(f)
    key_obj(flame, L @ Matrix.Translation(LIGHTER_TOP), f, (fs, fs, fs) if fs > 0 else (0.001, 0.001, 0.001))
for o in (cig, paper, brasa, lighter, flame):
    if o.animation_data and o.animation_data.action:
        o.animation_data.action.name = "ANIM_" + o.name.replace("ANIM_", "") + "_Fumar"

for name, f in (("ENCENEDOR", FLICK), ("ENCESA", ENCESA), ("CALADA", CALADA), ("FUM", FUM), ("APAGA", APAGA)):
    scene.timeline_markers.new(name, frame=f)

# ------------------------------------------- fum (només previsualització) ----
PUFFS = []
for i in range(7):
    ob = mesh_obj(f"ANIM_Fum_{i+1}", lambda bm: bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0), [M_FUM], col)
    ob.hide_select = True; PUFFS.append(ob)
for i, ob in enumerate(PUFFS):
    start = FUM + 3 * i; life = 22
    for f in range(FUM - 1, min(FRAME_END, start + life + 1) + 1):
        if f < start or f > start + life:
            key_obj(ob, Matrix.Translation(Vector((0, 0, -5))), f, (0.001, 0.001, 0.001)); continue
        t = (f - start) / life
        m, fwd_, up_ = mouth(start)
        dirv = (fwd_ * 0.85 + UP * 0.30 + RIGHT * 0.15).normalized()
        p = m + dirv * (0.02 + 0.26 * t) + Vector((0.01 * math.sin(i * 1.7 + t * 4), 0, 0))
        r_ = 0.010 + 0.045 * t
        s_ = r_ * (1.0 if t < 0.8 else max(0.001, (1 - t) / 0.2))
        key_obj(ob, Matrix.Translation(p), f, (s_, s_, s_))

# ------------------------------------------------------- verificació ------
log(f"cigarret: {CIG_LEN*100:.1f} cm; burilla final {cig_len(FRAME_END)*100:.1f} cm")
ev(CIG_MOUTH); m_, f_, _ = mouth(CIG_MOUTH)
Cg = C_cig(CIG_MOUTH)
log(f"filtre a {((Cg.translation - m_).length)*100:.1f} cm de la boca (frame {CIG_MOUTH}); objectiu 0.6")
for f in (FLICK, ENCESA, FLAME_OFF):
    Cg = C_cig(f); Lg = C_lig(f)
    top = Lg @ (LIGHTER_TOP + Vector((0, 0, 0.020)))
    log(f"  f{f}: flama (2 cm sobre l'encenedor) a {((top - tip_w(Cg, f)).length)*100:.1f} cm de la punta")
for f in range(CIG_MOUTH, CALADA_END + 1, 2):
    m_, _, _ = mouth(f); d = (C_cig(f).translation - m_).length
    if d > 0.012: log(f"  AVÍS f{f}: el filtre s'ha separat {d*100:.1f} cm de la boca")
for f in (APAGA, APAGA + 4, APAGA + 8):
    log(f"  f{f}: punta a {((tip_w(C_cig(f), f)).z - table_z)*100:+.1f} cm de la mesa")
def inside_count(f, obj, ids, margin=0.001):
    ev(f)
    dg = bpy.context.evaluated_depsgraph_get(); bvh = BVHTree.FromObject(obj, dg)
    be = body.evaluated_get(dg); me = be.to_mesh(); to_o = obj.matrix_world.inverted() @ be.matrix_world
    n = 0
    for i in ids:
        p = to_o @ me.vertices[i].co
        loc, nor, _, d = bvh.find_nearest(p, 0.05)
        if loc is not None and (p - loc).dot(nor) < -margin: n += 1
    be.to_mesh_clear(); return n
HAND_R = verts_of(("DEF-f_", "DEF-thumb", "DEF-hand", "DEF-palm"), "R")
log("vèrtexs de la mà dins l'objecte (cigarret / encenedor):")
for f in (GRAB_C + TAKE, CIG_MOUTH, ENCESA, CALADA_END, HOLD, APAGA, GRAB_L + TAKE, FLICK):
    log(f"  f{f:3d}: {inside_count(f, cig, HAND_R) + inside_count(f, paper, HAND_R):3d} / {inside_count(f, lighter, HAND_L):3d}")

# ------------------------------------------------------- ajudes d'escena ---
def box_obj(name, center, size):
    me = bpy.data.meshes.new(name)
    hx, hy, hz = (v * 0.5 for v in size)
    vs = [(x, y, z) for x in (-hx, hx) for y in (-hy, hy) for z in (-hz, hz)]
    fs = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    me.from_pydata(vs, [], fs); ob = bpy.data.objects.new(name, me); col.objects.link(ob)
    ob.matrix_world = rig.matrix_world @ (Matrix.Translation(center) @ Matrix((RIGHT, FWD, UP)).transposed().to_4x4())
    return ob
tc = hip_c + FWD * (table_near + table_depth * 0.5); tc.z = table_z - 0.02
box_obj("ANIM_Mesa", tc, (1.0, table_depth, 0.04))
sc = hip_c.copy(); sc.z = seat_hip_z - 0.12
box_obj("ANIM_Cadira", sc - FWD * 0.05, (0.48, 0.45, 0.06))
box_obj("ANIM_Terra", Vector((hip_c.x, hip_c.y, -0.01)) + FWD * 0.8, (4, 5, 0.02))
def camera(name, pos, target, lens):
    cd = bpy.data.cameras.new(name); cd.lens = lens; cd.clip_start = 0.01
    ob = bpy.data.objects.new(name, cd); col.objects.link(ob)
    pw = rig.matrix_world @ pos; tw = rig.matrix_world @ target
    ob.location = pw; ob.rotation_euler = (tw - pw).to_track_quat('-Z', 'Y').to_euler()
    return ob
sun_d = bpy.data.lights.new("ANIM_Sol", 'SUN'); sun_d.energy = 3.0
sun = bpy.data.objects.new("ANIM_Sol", sun_d); col.objects.link(sun)
sun.rotation_euler = (FWD * 0.6 + UP * 0.8 + RIGHT * 0.3).to_track_quat('Z', 'Y').to_euler()
cam_front = camera("ANIM_Cam_Jugador", player_eye, hip_c + UP * 0.48 + FWD * 0.15, 32)
cam_side  = camera("ANIM_Cam_Lateral", hip_c + RIGHT * 1.6 + FWD * 0.9 + UP * 0.75, hip_c + FWD * 0.30 + UP * 0.55, 35)
m1, _, _ = mouth(CIG_MOUTH)
cam_face  = camera("ANIM_Cam_Cara", m1 + FWD * 0.55 + LEFT * 0.25 + UP * 0.02, m1 + FWD * 0.06 - UP * 0.02, 60)

# --------------------------------------------------------- previews -------
if RENDER_PREVIEWS:
    r = scene.render
    old = (r.engine, r.resolution_x, r.resolution_y, r.resolution_percentage, r.filepath, scene.camera)
    old_fmt = r.image_settings.file_format
    r.image_settings.file_format = 'PNG'
    r.engine = 'BLENDER_EEVEE'
    try: scene.eevee.taa_render_samples = 16
    except Exception: pass
    if scene.world is None: scene.world = bpy.data.worlds.new('ANIM_Fons')
    scene.world.use_nodes = True
    scene.world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.05, 0.05, 0.055, 1)
    r.resolution_x, r.resolution_y, r.resolution_percentage = 640, 360, 100
    try:
        scene.display.shading.color_type = 'TEXTURE'; scene.display.shading.light = 'STUDIO'
    except Exception: pass
    for f_ in [f for f in os.listdir(PREVIEW_DIR) if f.endswith(".png")]:
        os.remove(os.path.join(PREVIEW_DIR, f_))
    for cam, tag, frames in ((cam_front, "jugador", PREVIEW_FRAMES), (cam_side, "lateral", PREVIEW_FRAMES),
                             (cam_face, "cara", [f for f in PREVIEW_FRAMES if 22 <= f <= 120])):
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
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Raul_fumar.blend"), copy=True)
log("FET. Previews a", PREVIEW_DIR)
