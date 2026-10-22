from pathlib import Path
import glob
import numpy as np
import trimesh
import fast_simplification

source = Path(glob.glob(r'C:\LacetaniaBackshotRollet\ModelImports\Hinata\source\*.glb')[0])
out = Path(r'C:\LacetaniaBackshotRollet\JuegoUnity\Assets\Juego\Models\Personajes\Hinata')
scene = trimesh.load(source, force='scene')
mesh = next(iter(scene.geometry.values()))
# The supplied GLB is a single static mesh. Pose its arms forward and down so
# the hands rest on the tabletop when placed at the opposite seat.
vertices = mesh.vertices.copy()
for side in (-1, 1):
    mask = (vertices[:, 0] * side > 0.11) & (vertices[:, 1] > 0.27) & (vertices[:, 1] < 0.36)
    original = vertices[mask].copy()
    pivot = np.array([side * 0.13, 0.315, 0.012])
    source_axis = np.array([float(side), 0., 0.])
    local = original - pivot
    along = local @ source_axis
    radial = local - np.outer(along, source_axis)
    upper_step = np.array([side * .08, -.29, .20]) / .12
    # Keep the elbow by the table and lay the forearm/hand across its surface.
    # The former downward angle buried the wrists inside the tabletop.
    fore_step = np.array([side * .005, -.012, .28]) / .12

    def rotated_radial(radials, step):
        direction = step / np.linalg.norm(step)
        axis = np.cross(source_axis, direction)
        sine = np.linalg.norm(axis)
        axis /= sine
        cosine = np.dot(source_axis, direction)
        return (radials * cosine + np.cross(axis, radials) * sine +
                np.outer(radials @ axis, axis) * (1 - cosine))

    elbow = .12
    centers = (pivot + np.outer(np.minimum(along, elbow), upper_step) +
               np.outer(np.maximum(along - elbow, 0), fore_step))
    upper_radial = rotated_radial(radial, upper_step)
    fore_radial = rotated_radial(radial, fore_step)
    elbow_blend = np.clip((along - .105) / .03, 0, 1)[:, None]
    pose = centers + upper_radial * (1 - elbow_blend) + fore_radial * elbow_blend
    blend = np.clip((original[:, 0] * side - 0.12) / 0.06, 0, 1)
    blend = blend * blend * (3 - 2 * blend)
    vertices[mask] = original * (1 - blend[:, None]) + pose * blend[:, None]
positions, faces, collapses = fast_simplification.simplify(
    vertices, mesh.faces.astype(np.int32), target_count=250000,
    preserve_border=True, return_collapses=True)
_, _, mapping = fast_simplification.replay_simplification(
    vertices.astype(np.float32), mesh.faces.astype(np.int32), collapses)
first = np.full(len(positions), -1, np.int64)
original = np.arange(len(mesh.vertices))
valid = (mapping >= 0) & (mapping < len(first))
first[mapping[valid]] = original[valid]
if np.any(first < 0):
    raise RuntimeError('Simplified mesh has vertices without source UV coordinates')
uv = mesh.visual.uv[first]
texture = mesh.visual.material.baseColorTexture
texture.convert('RGB').resize((2048, 2048)).save(out / 'Hinata_BaseColor.jpg', quality=92)
with (out / 'Hinata_Game.obj').open('w', encoding='ascii') as f:
    f.write('mtllib Hinata_Game.mtl\no Hinata\nusemtl Hinata_Material\n')
    for x, y, z in positions:
        f.write(f'v {x:.7f} {y:.7f} {z:.7f}\n')
    for u, v in uv:
        f.write(f'vt {u:.7f} {v:.7f}\n')
    for a, b, c in faces + 1:
        f.write(f'f {a}/{a} {b}/{b} {c}/{c}\n')
(out / 'Hinata_Game.mtl').write_text('newmtl Hinata_Material\nKd 1 1 1\nmap_Kd Hinata_BaseColor.jpg\n', encoding='ascii')
# The first-person seat must show her own real, textured arms while hiding her
# torso/head from the camera. Export the arm faces from the same posed mesh so
# both views share an identical pose and UV texture.
source_vertices = mesh.vertices[first]
arm_vertex = ((np.abs(source_vertices[:, 0]) > .135) &
              (source_vertices[:, 1] > .27) & (source_vertices[:, 1] < .36))
arm_faces = faces[np.all(arm_vertex[faces], axis=1)]
used = np.unique(arm_faces.reshape(-1))
remap = np.full(len(positions), -1, np.int32)
remap[used] = np.arange(len(used), dtype=np.int32)
def write_arms(name, arm_positions):
    with (out / name).open('w', encoding='ascii') as f:
        f.write('mtllib Hinata_Game.mtl\no Brazos_Hinata\nusemtl Hinata_Material\n')
        for x, y, z in arm_positions:
            f.write(f'v {x:.7f} {y:.7f} {z:.7f}\n')
        for u, v in uv[used]:
            f.write(f'vt {u:.7f} {v:.7f}\n')
        for a, b, c in remap[arm_faces] + 1:
            f.write(f'f {a}/{a} {b}/{b} {c}/{c}\n')

write_arms('Hinata_Brazos.obj', positions[used])
print(f'Exported {len(positions)} vertices and {len(faces)} faces; original {len(mesh.faces)} faces')
print(f'First-person arms: {len(used)} vertices and {len(arm_faces)} faces')
