import bpy, json, sys
from pathlib import Path
from mathutils import Vector

reports=[]
for path in sys.argv[sys.argv.index("--")+1:]:
    bpy.ops.wm.open_mainfile(filepath=path)
    rig=bpy.data.objects["rig"]
    for pb in rig.pose.bones:
        for c in list(pb.constraints):
            if c.target == rig if hasattr(c,"target") else False:
                if getattr(c,"subtarget","") and c.subtarget not in rig.pose.bones: pb.constraints.remove(c)
    props=[o for o in bpy.context.scene.objects if o.type=="MESH" and
           (o.name.startswith(("Sphere.0","cap","White Monster")) or "pillbottle" in o.name.lower() or o.name=="Cylinder003")]
    d={"file":path,"rig_matrix":[list(row) for row in rig.matrix_world],"props":[o.name for o in props],"frames":[]}
    for frame in [1,20,40,60,80,100,120,149,166]:
        if frame > bpy.context.scene.frame_end:continue
        bpy.context.scene.frame_set(frame);bpy.context.view_layer.update()
        row={"frame":frame,"bones":{},"props":{}}
        for name in ["DEF-spine","DEF-spine.006","DEF-hand.R","DEF-hand.L"]:
            if name in rig.pose.bones:
                row["bones"][name]=[round(x,4) for x in (rig.matrix_world @ rig.pose.bones[name].matrix).translation]
        for o in props:
            corners=[o.matrix_world @ Vector(c) for c in o.bound_box]
            center=sum(corners,Vector())/8
            row["props"][o.name]={"origin":[round(x,4) for x in o.matrix_world.translation],"center":[round(x,4) for x in center]}
        d["frames"].append(row)
    reports.append(d)
Path("C:/LacetaniaBackshotRollet/ModelImports/ItemAnimations/motion.json").write_text(json.dumps(reports,indent=2))
