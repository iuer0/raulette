import bpy, json
from pathlib import Path
root=Path(__file__).resolve().parents[2]
bpy.ops.wm.open_mainfile(filepath=str(root/'ModelImports/Albert/Albert_final.blend'))
print('ALBERT_OBJECTS',[(o.name,o.type,len(o.data.vertices) if o.type=='MESH' else '') for o in bpy.context.scene.objects])
for o in bpy.context.scene.objects:
 if o.type=='ARMATURE': print('ALBERT_BONES',o.name,[b.name for b in o.data.bones][:25])
 if o.type=='MESH':print('ALBERT_MATS',o.name,[(m.name,[n.image.name for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image]) for m in o.data.materials if m])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'ModelImports/Smoking/Raul_Fumar.fbx'))
print('SMOKING_OBJECTS',[(o.name,o.type,o.parent.name if o.parent else None) for o in bpy.context.scene.objects])
for o in bpy.context.scene.objects:
 if o.type=='ARMATURE':print('SMOKING_BONES',o.name,[b.name for b in o.data.bones][:25])
print('SMOKING_ACTIONS',[(a.name,list(a.frame_range)) for a in bpy.data.actions])
