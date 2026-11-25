import bpy
from mathutils import Vector
bpy.ops.wm.open_mainfile(filepath=r'C:\Users\Personal\Downloads\Raul_final.blend')
g=bpy.data.objects['ANIM_Pistola']
for f in [1,45,55]:
 bpy.context.scene.frame_set(f)
 print('GUNDATA',f,'rot',list(g.rotation_euler),'scale',list(g.scale),'bounds', [list(v) for v in g.bound_box], 'matrix',list(g.matrix_world))
print('USED', sorted(set(p.material_index for p in bpy.data.objects['Mesh'].data.polygons)))
