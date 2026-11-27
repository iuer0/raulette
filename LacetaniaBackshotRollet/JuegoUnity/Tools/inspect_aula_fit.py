import bpy
bpy.ops.wm.open_mainfile(filepath=r'C:\LacetaniaBackshotRollet\ModelImports\Raul\Raul_animacion_original.blend')
r=bpy.data.objects['rig'];bpy.context.scene.frame_set(1)
for n in ['DEF-thigh.L','DEF-shin.L','DEF-foot.L','DEF-toe.L','DEF-spine','DEF-spine.006','DEF-hand.R']:
 b=r.pose.bones[n];print('BONE',n,list(r.matrix_world@b.head),list(r.matrix_world@b.tail))
