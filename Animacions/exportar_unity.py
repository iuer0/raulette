# =============================================================================
#  Exporta una animació del Raül a FBX per a Unity (Lacetania Backshot Rollet)
# -----------------------------------------------------------------------------
#  Ús (s'obre el .blend que ha generat l'script de l'animació):
#    flatpak run org.blender.Blender -b "$PWD/Raul_esposat.blend" -P "$PWD/exportar_unity.py"
#  Sortides a Animacions/Unity/:
#    <Acció>.fbx          malla + ossos DEF (deformen la malla) + objectes animats (esposes, pistola...)
#                         en un sol clip, cuinat frame a frame i sense simplificar (els contactes mà-objecte).
#    <Acció>.events.json  marcadors de la línia de temps (CLIC1, DISPAR...) -> animation events a Unity
#                         (els llegeix Unity/Editor/RaulAnimacionsImporter.cs).
#  No desa res al .blend: només treu les ajudes (mesa, càmeres) abans d'exportar.
# =============================================================================

import bpy, os, json

HERE = os.path.dirname(bpy.data.filepath)
OUT_DIR = os.path.join(HERE, "Unity")
os.makedirs(OUT_DIR, exist_ok=True)
scene = bpy.context.scene
rig = bpy.data.objects["rig"]
body = bpy.data.objects["Mesh"]
action = rig.animation_data.action if rig.animation_data else None
if action is None: raise RuntimeError("El rig no té cap acció: executa primer l'script de l'animació.")
name = action.name

# Fora les ajudes (mesa, cadira, terra, càmeres): no han d'anar al joc.
helpers = bpy.data.collections.get("ANIM_Ajudes")
if helpers:
    for o in list(helpers.objects): bpy.data.objects.remove(o, do_unlink=True)
props = [o for o in bpy.data.objects if o.name.startswith("ANIM_") and o.type in ('MESH', 'EMPTY')]
for o in props:
    o.name = o.name.replace("ANIM_", "", 1)          # a Unity: "Esposa_A", "Pistola"...

bpy.ops.object.select_all(action='DESELECT')
for o in [rig, body] + props: o.select_set(True)
bpy.context.view_layer.objects.active = rig

fbx = os.path.join(OUT_DIR, name + ".fbx")
bpy.ops.export_scene.fbx(
    filepath=fbx, use_selection=True, object_types={'ARMATURE', 'MESH', 'EMPTY'},
    apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
    use_armature_deform_only=True, add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
    mesh_smooth_type='FACE', use_mesh_modifiers=True,
    bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
    bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_step=1.0,
    bake_anim_simplify_factor=0.0,
    path_mode='COPY', embed_textures=True)

info = {
    "clip": name, "fps": scene.render.fps, "frame_start": scene.frame_start, "frame_end": scene.frame_end,
    "loop": False,
    "events": [{"name": m.name, "frame": m.frame} for m in sorted(scene.timeline_markers, key=lambda m: m.frame)],
}
with open(os.path.join(OUT_DIR, name + ".events.json"), "w", encoding="utf-8") as fh:
    json.dump(info, fh, indent=2, ensure_ascii=False)
print("[Exportar]", fbx, f"({os.path.getsize(fbx) / 1e6:.1f} MB)", "events:", [e["name"] for e in info["events"]],
      "objectes:", [o.name for o in props])
