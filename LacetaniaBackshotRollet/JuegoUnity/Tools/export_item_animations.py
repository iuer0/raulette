"""Bake only the supplied item takes and props; never export their classroom."""
import bpy, json, math
from pathlib import Path
from mathutils import Matrix

ROOT=Path("C:/LacetaniaBackshotRollet")
OUT=ROOT/"JuegoUnity/Assets/Juego/Models/ItemAnimations"
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(ROOT/"ModelImports/Raul/Raul_animacion_original.blend"))
reference=bpy.data.objects["rig"]
def remove_broken_ears(rig):
    for pb in rig.pose.bones:
        for c in list(pb.constraints):
            if hasattr(c,"target") and c.target==rig and getattr(c,"subtarget","") and c.subtarget not in rig.pose.bones:
                pb.constraints.remove(c)

def seated_frame(rig):
    def point(name):return (rig.matrix_world @ rig.pose.bones[name].matrix).translation
    origin=point("DEF-spine")
    up=(point("DEF-spine.006")-origin).normalized()
    right=(point("DEF-upper_arm.R")-point("DEF-upper_arm.L")).normalized()
    side=up.cross(right).normalized()
    right=side.cross(up).normalized()
    matrix=Matrix((right,side,up)).transposed().to_4x4()
    matrix.translation=origin
    return matrix

remove_broken_ears(reference)
bpy.context.scene.frame_set(1);bpy.context.view_layer.update()
reference_frame=seated_frame(reference)
rest={b.name:b.matrix_local.copy() for b in reference.data.bones}

for key, source_path, end, prop_names in [
    ("Lupa","E:/AnimacionLupa.blend",155,["Cylinder003"]),
    ("Monster","E:/AnimacionMonster.blend",168,["White Monster color mm"]),
    ("Pildoras","E:/AnimacionPildoras.blend",115,["cap","Sphere.029","Sphere.030","Sphere.031","Sphere.032","Sphere.033","Sphere.034"])
]:
    bpy.ops.wm.open_mainfile(filepath=str(ROOT/"ModelImports/ItemAnimations/Originales"/Path(source_path).name))
    scene=bpy.context.scene
    fps=scene.render.fps
    source=bpy.data.objects["rig"]
    worst=max(max(abs(b.matrix_local[i][j]-rest[b.name][i][j]) for i in range(4) for j in range(4))
              for b in source.data.bones if b.use_deform and b.name in rest)
    if worst > .001: raise RuntimeError(f"{key}: incompatible rest skeleton {worst}")
    for bone in source.pose.bones:
        for c in list(bone.constraints):
            if hasattr(c,"target") and c.target==source and getattr(c,"subtarget","") and c.subtarget not in source.pose.bones:
                bone.constraints.remove(c)
    scene.frame_set(1);bpy.context.view_layer.update()
    alignment=reference_frame @ seated_frame(source).inverted()
    source_world=source.matrix_world.copy()
    targets=[]
    folder=OUT/key
    folder.mkdir(exist_ok=True)
    (folder/"Textures").mkdir(exist_ok=True)
    mats={}
    materials=[]
    for prop_name in prop_names:
        obj=bpy.data.objects[prop_name]
        for mat in obj.data.materials:
            if mat.name in mats:continue
            tag=f"Item_{key}_{len(materials)}"
            entry={"name":tag,"color":[.3,.3,.3,1],"metallic":0,"roughness":.6,"texture":""}
            if mat.use_nodes:
                shader=next((n for n in mat.node_tree.nodes if n.type=="BSDF_PRINCIPLED"),None)
                if shader:
                    entry.update(color=list(shader.inputs["Base Color"].default_value),
                                 metallic=shader.inputs["Metallic"].default_value,
                                 roughness=shader.inputs["Roughness"].default_value)
                    link=shader.inputs["Base Color"].links
                    if link and link[0].from_node.type=="TEX_IMAGE":
                        img=link[0].from_node.image
                        if img and img.size[0]>0:
                            filename=tag+".png"
                            img.filepath_raw=str(folder/"Textures"/filename);img.file_format="PNG";img.save()
                            entry["texture"]="Textures/"+filename;entry["color"]=[1,1,1,1]
                        elif key=="Monster":
                            entry["texture"]="existing-monster";entry["color"]=[1,1,1,1]
            mats[mat.name]=(mat,tag)
            materials.append(entry)
    for mat,tag in mats.values():mat.name=tag
    rig=bpy.data.objects.new("MotionRig",source.data.copy())
    scene.collection.objects.link(rig)
    rig.matrix_world=alignment @ source_world
    rig.animation_data_clear()
    bpy.context.view_layer.update()
    for pb in rig.pose.bones:
        for c in list(pb.constraints):pb.constraints.remove(c)
        pb.rotation_mode="QUATERNION"
    targets.append(rig)
    props=[]
    for i,name in enumerate(prop_names):
        original=bpy.data.objects[name]
        copy=bpy.data.objects.new("Item_"+key+("_"+str(i) if i else ""),original.data.copy())
        scene.collection.objects.link(copy)
        copy.rotation_mode="QUATERNION"
        props.append((original,copy))
        targets.append(copy)
    for frame in range(1,end+1):
        scene.frame_set(frame)
        deps=bpy.context.evaluated_depsgraph_get()
        evaluated=source.evaluated_get(deps)
        matrices={b.name:b.matrix.copy() for b in evaluated.pose.bones}
        for pb in rig.pose.bones:
            pose=matrices[pb.name]
            if pb.parent:
                basis=pb.bone.convert_local_to_pose(pose, pb.bone.matrix_local,
                    parent_matrix=matrices[pb.parent.name], parent_matrix_local=pb.parent.bone.matrix_local,
                    invert=True)
            else:
                basis=pb.bone.convert_local_to_pose(pose, pb.bone.matrix_local, invert=True)
            pb.matrix_basis=basis
            pb.keyframe_insert("location",frame=frame)
            pb.keyframe_insert("rotation_quaternion",frame=frame)
            pb.keyframe_insert("scale",frame=frame)
        normalize=alignment
        for original,copy in props:
            copy.matrix_world=normalize @ original.evaluated_get(deps).matrix_world
            copy.keyframe_insert("location",frame=frame)
            copy.keyframe_insert("rotation_quaternion",frame=frame)
            copy.keyframe_insert("scale",frame=frame)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in targets:
        obj.hide_set(False);obj.hide_viewport=False;obj.select_set(True)
    scene.frame_start=1;scene.frame_end=end;scene.frame_set(1)
    bpy.context.view_layer.update()
    error=max((rig.pose.bones[name].matrix.translation-source.pose.bones[name].matrix.translation).length
              for name in ("DEF-spine","DEF-spine.006","DEF-hand.L","DEF-hand.R"))
    print("BAKE_ERROR",key,error,flush=True)
    if error > .002: raise RuntimeError(f"{key}: pose bake error {error}")
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(folder/(key+".fbx")),use_selection=True,
        object_types={"MESH","ARMATURE"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,
        use_armature_deform_only=True,bake_anim=True,bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,bake_anim_simplify_factor=0,
        path_mode="STRIP",use_mesh_modifiers=True)
    (folder/"manifest.json").write_text(json.dumps({"key":key,"fps":fps,"frames":end,"materials":materials},indent=2),encoding="utf-8")
    print("ITEM_EXPORTED",key,"frames",end,"fps",fps,"rest error",worst,flush=True)
