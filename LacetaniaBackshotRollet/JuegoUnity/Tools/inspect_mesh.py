import bpy
bpy.ops.wm.open_mainfile(filepath=r'C:\Users\Personal\Downloads\Raul_final.blend')
m=bpy.data.objects['Mesh']; r=bpy.data.objects['rig']
print('MODIFIERS',[(x.name,x.type,x.object.name if x.type=='ARMATURE' and x.object else '') for x in m.modifiers])
print('GROUPS',[(v.name) for v in m.vertex_groups][:40])
for f in [1,45,55]:
 bpy.context.scene.frame_set(f); dg=bpy.context.evaluated_depsgraph_get(); e=m.evaluated_get(dg)
 print('EVAL',f, 'top', max((e.matrix_world@v.co).z for v in e.data.vertices),'sample',[(i,list(e.matrix_world@e.data.vertices[i].co)) for i in [100,500,1000] if i<len(e.data.vertices)])
