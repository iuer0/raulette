import bpy
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=r'C:\Users\Personal\Downloads\Raul_final.blend')
m=bpy.data.objects['Mesh'];r=bpy.data.objects['rig'];mod=m.modifiers[0]
print('MOD',mod.show_viewport,mod.show_render,mod.use_vertex_groups, mod.use_bone_envelopes,'POSE',r.data.pose_position)
g=m.vertex_groups['DEF-hand.R'].index
ids=[v.index for v in m.data.vertices if any(w.group==g and w.weight>.1 for w in v.groups)]
print('HAND_IDS',ids)
for f in [1,45]:
 bpy.context.scene.frame_set(f);e=m.evaluated_get(bpy.context.evaluated_depsgraph_get());print('HAND_EVAL',f,[(i,list(e.matrix_world@e.data.vertices[i].co)) for i in ids[:6]])
print('SHAPEKEYS',[(k.name,k.value) for k in m.data.shape_keys.key_blocks] if m.data.shape_keys else [])
