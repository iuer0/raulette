import bpy,os,json
ROOT=r'C:/LacetaniaBackshotRollet'
OUT=ROOT+'/JuegoUnity/Assets/Juego/Models/Objetos/Defibrillator'
os.makedirs(OUT+'/Textures',exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=ROOT+'/ModelImports/Defibrillator/source/untitled.blend',load_ui=False)
image=bpy.data.images.get('main body')
image.filepath=ROOT+'/ModelImports/Defibrillator/textures/main_body_w_texture.png'
image.reload()
for image in bpy.data.images:
 if image.name=='Render Result' or not image.size[0]:continue
 image.filepath_raw=OUT+'/Textures/'+('Coils.png' if image.name=='coil' else 'MainBody.png')
 image.file_format='PNG';image.save()
manifest=[]
for mat in bpy.data.materials:
 if mat.name=='Dots Stroke':continue
 output=next((n for n in mat.node_tree.nodes if n.type=='OUTPUT_MATERIAL' and n.is_active_output),None)
 node=output.inputs['Surface'].links[0].from_node if output and output.inputs['Surface'].links else None
 entry={'name':mat.name,'color':list(node.inputs['Base Color'].default_value) if node and node.type=='BSDF_PRINCIPLED' else [1,1,1,1],'texture':''}
 if node and node.type=='BSDF_PRINCIPLED':
  links=node.inputs['Base Color'].links
  if links and links[0].from_node.type=='TEX_IMAGE':
   entry['texture']='Coils.png' if links[0].from_node.image.name=='coil' else 'MainBody.png'
   entry['color']=[1,1,1,1]
 print('MATERIAL_EXPORT',entry)
 manifest.append(entry)
# Stable semantic names for the separate supplied paddles and cables.
names={'Plane':'Defibrillator_Body','Plane.001':'Paddle_Left','Plane.002':'Paddle_Right','Circle':'Cable_Left','Circle.001':'Cable_Right','BezierCurve':'Wire_Left','BezierCurve.001':'Wire_Right'}
bpy.ops.object.select_all(action='DESELECT')
for obj in list(bpy.data.objects):
 if obj.type in {'MESH','CURVE'}:
  obj.hide_set(False);obj.hide_viewport=False;obj.select_set(True)
  if obj.name in names:obj.name=names[obj.name]
bpy.ops.object.convert(target='MESH')
bpy.ops.export_scene.fbx(filepath=OUT+'/Defibrillator.fbx',use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP')
with open(OUT+'/materials.json','w',encoding='utf8') as file:json.dump({'materials':manifest},file,indent=2)
