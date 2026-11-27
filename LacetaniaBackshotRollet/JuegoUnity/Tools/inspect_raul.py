import bpy, json, sys
from mathutils import Vector
for path in [r'C:\LacetaniaBackshotRollet\ModelImports\Raul\source\Raul_final.blend', r'C:\Users\Personal\Downloads\Raul_final.blend']:
    bpy.ops.wm.open_mainfile(filepath=path)
    print('RAUL_FILE', path, 'FRAMES', bpy.context.scene.frame_start, bpy.context.scene.frame_end, 'FPS', bpy.context.scene.render.fps)
    for o in bpy.data.objects:
        if o.type in ('MESH','ARMATURE') and not o.name.startswith(('WGT','metarig')):
            print('OBJECT', o.name, o.type, 'loc',list(o.location), 'dim',list(o.dimensions),'parent',o.parent.name if o.parent else None)
            if o.type=='MESH': print('MATERIALS', [(m.name if m else None) for m in o.data.materials])
            if o.type=='ARMATURE':
                print('BONES', [(b.name,list(b.head_local),list(b.tail_local)) for b in o.data.bones if b.use_deform and any(s in b.name.lower() for s in ['hand','head','spine','thigh'])])
            if o.animation_data: print('ACTIVE',o.animation_data.action.name if o.animation_data.action else None, 'NLA',[(t.name,[(s.name,s.frame_start,s.frame_end) for s in t.strips]) for t in o.animation_data.nla_tracks])
    for a in bpy.data.actions: print('ACTION',a.name,list(a.frame_range))
    print('MARKERS',[(m.name,m.frame) for m in bpy.context.scene.timeline_markers])
    print('MATERIAL_INFO', [(m.name, [(n.type, list(n.inputs['Base Color'].default_value) if n.type=='BSDF_PRINCIPLED' else n.image.name if n.type=='TEX_IMAGE' and n.image else '') for n in m.node_tree.nodes if n.type in ('TEX_IMAGE','BSDF_PRINCIPLED')]) for m in bpy.data.materials if m.use_nodes])

