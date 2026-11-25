"""Build the seated Guille using the Blender skin and the FBX appearance."""
import argparse
import json
from pathlib import Path
import sys

import bpy


def apply_appearance(mesh, fbx_mesh):
    """Match faces by vertex IDs so FBX loop ordering cannot shift the decals."""
    if len(mesh.data.vertices) != len(fbx_mesh.data.vertices):
        raise ValueError("Guille inputs have different vertex counts")
    for original, textured in zip(mesh.data.vertices, fbx_mesh.data.vertices):
        original_world = mesh.matrix_world @ original.co
        textured_world = fbx_mesh.matrix_world @ textured.co
        if (original_world * .91 - textured_world).length > .0001:
            raise ValueError(f"Guille input vertices differ at {original.index}")

    fbx_faces = {tuple(sorted(face.vertices)): face for face in fbx_mesh.data.polygons}
    if len(fbx_faces) != len(mesh.data.polygons):
        raise ValueError("Guille inputs have different face topology")
    mesh.data.materials.clear()
    for material in fbx_mesh.data.materials:
        mesh.data.materials.append(material)

    source_uv = fbx_mesh.data.uv_layers.active.data
    target_uv = mesh.data.uv_layers.active.data
    for face in mesh.data.polygons:
        source = fbx_faces[tuple(sorted(face.vertices))]
        face.material_index = source.material_index
        uv_by_vertex = {
            fbx_mesh.data.loops[index].vertex_index: source_uv[index].uv.copy()
            for index in source.loop_indices
        }
        for index in face.loop_indices:
            target_uv[index].uv = uv_by_vertex[mesh.data.loops[index].vertex_index]


def export_materials(mesh, output):
    textures = output / "Textures"
    textures.mkdir(parents=True, exist_ok=True)
    materials = []
    for index, material in enumerate(mesh.data.materials):
        shader = next(node for node in material.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
        base_color = shader.inputs["Base Color"]
        entry = {
            "name": material.name,
            "color": list(base_color.default_value),
            "texture": "",
            "roughness": shader.inputs["Roughness"].default_value,
            "metallic": shader.inputs["Metallic"].default_value,
            "clampTexture": False,
        }
        if base_color.is_linked:
            image_node = base_color.links[0].from_node
            image = image_node.image
            if image is None or not image.size[0]:
                raise ValueError(f"Missing texture for {material.name}")
            entry["texture"] = f"Guille_{index}.png"
            entry["color"] = [1, 1, 1, 1]
            entry["clampTexture"] = image_node.extension == "EXTEND"
            image.file_format = "PNG"
            image.save(filepath=str(textures / entry["texture"]))
        materials.append(entry)
    (output / "materials.json").write_text(
        json.dumps({"materials": materials}, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )


def main():
    root = Path(__file__).resolve().parents[2]
    sources = root / "ModelImports" / "Guille"
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=Path, default=root / "JuegoUnity/Assets/Juego/Models/Personajes/Guille")
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(sources / "GuilleV2.5_pierna_para_Mixamo.fbx"))
    fbx_mesh = next(obj for obj in bpy.context.scene.objects if obj.type == "MESH")
    with bpy.data.libraries.load(str(sources / "ModeloGuilleV2.5.1-RopaConLogo.blend"), link=False) as (_, imported):
        imported.objects = ["Mesh", "rig"]
    mesh, original_rig = imported.objects
    scene = bpy.context.scene
    scene.collection.objects.link(original_rig)
    scene.collection.objects.link(mesh)
    bpy.context.view_layer.update()
    apply_appearance(mesh, fbx_mesh)

    animation = root / "ModelImports/Raul/Raul_animacion_original.blend"
    with bpy.data.libraries.load(str(animation), link=False) as (_, imported):
        imported.objects = ["rig", "ANIM_Pistola"]
    rig, gun = imported.objects
    scene.collection.objects.link(rig)
    scene.collection.objects.link(gun)
    for bone in original_rig.data.bones:
        if not bone.use_deform:
            continue
        reference = rig.data.bones.get(bone.name)
        if reference is None or max(
            abs(reference.matrix_local[i][j] - bone.matrix_local[i][j])
            for i in range(4) for j in range(4)
        ) > .0001:
            raise ValueError(f"Incompatible rest bone: {bone.name}")

    world = mesh.matrix_world.copy()
    mesh.parent = rig
    mesh.matrix_world = world
    for modifier in mesh.modifiers:
        if modifier.type == "ARMATURE":
            modifier.object = rig
    rig.name = "GuilleRig"
    rig.animation_data.action = rig.animation_data.action.copy()
    rig.animation_data.action.name = "Guille_Coger_Apuntar_Disparar"
    gun.animation_data.action = gun.animation_data.action.copy()
    gun.animation_data.action.name = "Guille_Arma"
    for bone in rig.pose.bones:
        for constraint in list(bone.constraints):
            if (constraint.type in {"DAMPED_TRACK", "STRETCH_TO"} and constraint.target == rig
                    and constraint.subtarget and constraint.subtarget not in rig.pose.bones):
                bone.constraints.remove(constraint)

    export_materials(mesh, args.output)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in (mesh, rig, gun):
        obj.hide_set(False)
        obj.hide_viewport = False
        obj.select_set(True)
    for name, y in (("Guille_Muzzle", .2213), ("Guille_Muzzle_Aim", .3213)):
        marker = bpy.data.objects.new(name, None)
        scene.collection.objects.link(marker)
        marker.parent = gun
        marker.location = (0, y, .083)
        marker.select_set(True)
    scene.frame_start, scene.frame_end = 1, 104
    scene.render.fps = 30
    bpy.context.view_layer.objects.active = rig
    scene.frame_set(1)
    bpy.ops.export_scene.fbx(
        filepath=str(args.output / "Guille_Final.fbx"), use_selection=True,
        object_types={"MESH", "ARMATURE", "EMPTY"}, axis_forward="-Z", axis_up="Y",
        add_leaf_bones=False, use_armature_deform_only=True, bake_anim=True,
        bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0,
        path_mode="STRIP", use_mesh_modifiers=True,
    )
    print("EXPORTED_GUILLE", args.output)


if __name__ == "__main__":
    main()
