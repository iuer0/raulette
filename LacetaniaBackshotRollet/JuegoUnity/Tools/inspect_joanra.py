import bpy,json
from pathlib import Path
ROOT=Path('C:/LacetaniaBackshotRollet')
OUT=ROOT/'ModelImports/JoanRamon'; OUT.mkdir(parents=True,exist_ok=True)
report=[]
for path in [OUT/'JoanRa_final.blend',OUT/'JoanRa_Mixamo.fbx',ROOT/'ModelImports/Raul/Raul_animacion_original.blend']:
 if path.suffix=='.blend':bpy.ops.wm.open_mainfile(filepath=str(path))
 else:
  bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(path))
 bpy.context.view_layer.update()
 r={'file':str(path),'objects':[],'images':[]}
 for o in bpy.context.scene.objects:
  if o.type not in ('ARMATURE','MESH') or o.name.startswith('WGT'):continue
  d={'name':o.name,'type':o.type,'matrix':[list(x) for x in o.matrix_world],'dimensions':list(o.dimensions)}
  if o.type=='MESH':
   d.update(vertices=len(o.data.vertices),faces=len(o.data.polygons),groups=[g.name for g in o.vertex_groups],materials=[m.name if m else '' for m in o.data.materials],uv=[l.name for l in o.data.uv_layers],modifiers=[(m.type,getattr(m,'object',None).name if getattr(m,'object',None) else None) for m in o.modifiers])
  else:d['bones']=[{'name':b.name,'deform':b.use_deform,'matrix':[list(x) for x in b.matrix_local]} for b in o.data.bones]
  r['objects'].append(d)
 for im in bpy.data.images:r['images'].append({'name':im.name,'packed':bool(im.packed_file),'size':list(im.size),'path':im.filepath})
 report.append(r)
(OUT/'audit.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print('JOANRA_AUDIT_DONE')
