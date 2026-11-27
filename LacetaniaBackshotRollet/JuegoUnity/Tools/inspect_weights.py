import bpy
from collections import defaultdict
bpy.ops.wm.open_mainfile(filepath=r'C:\Users\Personal\Downloads\Raul_final.blend')
m=bpy.data.objects['Mesh'];r=bpy.data.objects['rig'];tot=defaultdict(float)
for v in m.data.vertices:
 for g in v.groups:tot[m.vertex_groups[g.group].name]+=g.weight
for name,w in sorted(tot.items()): print('WEIGHT',name,round(w,1),'EXISTS',name in r.data.bones)
print('DEFORM', [b.name for b in r.data.bones if b.use_deform])
