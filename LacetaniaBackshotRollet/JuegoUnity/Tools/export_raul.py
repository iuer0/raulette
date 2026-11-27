"""Export only the supplied final character, baked Rigify motion and animated gun.
Run with Blender --background --python; embedded scripts remain disabled.
"""
import bpy, json, os
from mathutils import Vector
ROOT = r'C:\LacetaniaBackshotRollet'
OUT = ROOT + r'\JuegoUnity\Assets\Juego\Models\Personajes\Raul'
os.makedirs(OUT + '/Textures', exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=ROOT + r'\ModelImports\Raul\Raul_animacion_original.blend')
scene = bpy.context.scene
mesh, rig, gun = [bpy.data.objects[n] for n in ('Mesh', 'rig', 'ANIM_Pistola')]
manifest = []
for mat in mesh.data.materials:
    entry = {'name': mat.name, 'color': [0.5,0.5,0.5,1], 'texture': ''}
    if mat.use_nodes:
        for node in mat.node_tree.nodes:
            if node.type != 'BSDF_PRINCIPLED': continue
            entry['color'] = list(node.inputs['Base Color'].default_value)
            links = node.inputs['Base Color'].links
            if links and links[0].from_node.type == 'TEX_IMAGE':
                img = links[0].from_node.image
                if img and img.size[0]:
                    filename = 'Raul_' + str(len(manifest)) + '.png'
                    img.filepath_raw = OUT + '/Textures/' + filename
                    img.file_format = 'PNG'
                    img.save()
                    entry['texture'] = filename
                    entry['color'] = [1,1,1,1]
    manifest.append(entry)
with open(OUT + '/materials.json','w',encoding='utf-8') as f: json.dump({'materials':manifest}, f, ensure_ascii=False, indent=2)
# Remove invalid ear references left in the supplied rig; no executable rig UI is required.
for pb in rig.pose.bones:
    for c in list(pb.constraints):
        if c.type in {'DAMPED_TRACK','STRETCH_TO'} and c.subtarget and c.target == rig and c.subtarget not in rig.pose.bones:
            pb.constraints.remove(c)
bpy.ops.object.select_all(action='DESELECT')
for o in (mesh,rig,gun):
    o.hide_set(False); o.hide_viewport=False; o.select_set(True)
# Export two marker empties in the gun's own coordinates. Their separation
# defines the barrel direction independently of FBX's unit and axis conversion.
for name, y in [('Raul_Muzzle', .2213), ('Raul_Muzzle_Aim', .3213)]:
    marker = bpy.data.objects.new(name, None)
    scene.collection.objects.link(marker)
    marker.parent = gun
    marker.location = (0, y, .083)
    marker.select_set(True)
bpy.context.view_layer.objects.active = rig
scene.frame_start, scene.frame_end = 1,104
scene.frame_set(1)
for fr in (1,20,35,45,55,65,85,104):
    scene.frame_set(fr)
    print('POSE',fr,'gun',list(gun.matrix_world.translation),'hand',list(rig.matrix_world @ rig.pose.bones['DEF-hand.R'].head),'head',list(rig.matrix_world @ rig.pose.bones['DEF-spine.006'].head))
scene.frame_set(1)
bpy.ops.export_scene.fbx(filepath=OUT+'/Raul_Final.fbx', use_selection=True,
    object_types={'MESH','ARMATURE','EMPTY'}, axis_forward='-Z', axis_up='Y',
    add_leaf_bones=False, use_armature_deform_only=True, bake_anim=True,
    bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
    bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0,
    path_mode='STRIP', use_mesh_modifiers=True)
print('EXPORTED_RAUL', OUT)
