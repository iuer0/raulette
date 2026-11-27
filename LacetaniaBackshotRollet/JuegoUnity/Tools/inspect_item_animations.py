import bpy, json, sys
from pathlib import Path

report = []
for path in sys.argv[sys.argv.index("--")+1:]:
    bpy.ops.wm.open_mainfile(filepath=path)
    scene = bpy.context.scene
    data = {"file": path, "frames": [scene.frame_start, scene.frame_end], "fps": scene.render.fps,
            "objects": [], "actions": [], "images": []}
    for obj in scene.objects:
        entry = {"name": obj.name, "type": obj.type, "parent": obj.parent.name if obj.parent else None,
                 "location": list(obj.location), "scale": list(obj.scale),
                 "dimensions": list(obj.dimensions),
                 "action": obj.animation_data.action.name if obj.animation_data and obj.animation_data.action else None}
        if obj.type == "ARMATURE":
            entry["bones"] = [b.name for b in obj.data.bones]
        if obj.type == "MESH":
            entry["vertices"] = len(obj.data.vertices)
            entry["materials"] = [m.name if m else None for m in obj.data.materials]
        data["objects"].append(entry)
    for action in bpy.data.actions:
        data["actions"].append({"name": action.name, "range": list(action.frame_range)})
    for im in bpy.data.images:
        data["images"].append({"name": im.name, "path": im.filepath, "packed": bool(im.packed_file), "size": list(im.size)})
    report.append(data)
out = Path("C:/LacetaniaBackshotRollet/ModelImports/ItemAnimations/audit.json")
out.parent.mkdir(parents=True, exist_ok=True)
out.write_text(json.dumps(report, indent=2), encoding="utf-8")
print("ITEM_AUDIT", out)
