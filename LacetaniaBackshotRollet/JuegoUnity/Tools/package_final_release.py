"""Package only the playable Windows runtime; never ship the project or debug folders."""
from pathlib import Path
import shutil, zipfile, hashlib, json
root=Path(__file__).resolve().parents[2]
source=root/'JuegoWindows'
destination=root/'Distribucion/Raulette-1.0.0-Windows'
if destination.exists():
    raise SystemExit(f'Destination already exists; review before replacing: {destination}')
destination.mkdir(parents=True)
for name in ['Raulette.exe','UnityCrashHandler64.exe']:
    shutil.copy2(source/name,destination/name)
for file in source.glob('*.dll'):
    shutil.copy2(file,destination/file.name)
for name in ['Raulette_Data','MonoBleedingEdge','D3D12']:
    if (source/name).exists():
        shutil.copytree(source/name,destination/name,ignore=shutil.ignore_patterns('*.pdb','*.mdb','*_DoNotShip*','*.log'))
(destination/'LEEME.txt').write_text('''RAULETTE 1.0.0 — Windows 64 bits

Extrae toda esta carpeta y abre Raulette.exe.
Mantén Raulette_Data, MonoBleedingEdge y las DLL junto al ejecutable.
No copies únicamente el archivo EXE.

El tutorial explica el juego antes de la primera partida.
Ratón: elegir personaje, objetos y objetivo; otro clic sobre el objetivo dispara.
Cambiar objetivo: texto de la parte inferior.
Escape: cancelar selección o regresar al menú según el estado de la partida.
Mantener Espacio: saltar la introducción de arranque.
Los ajustes de vídeo y de sonido están en el menú principal.
Vídeo: resolución, Hz compatibles en pantalla completa, límite de FPS y V-Sync.
Con V-Sync activado, los FPS se sincronizan con el monitor; se conserva tu límite para cuando lo desactives.

Personajes: Guille, Raúl, Joan Ramon y Albert. Cada jugador elige uno distinto.
''',encoding='utf-8')
archive=destination.parent/'Raulette-1.0.0-Windows.zip'
with zipfile.ZipFile(archive,'x',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for file in sorted(destination.rglob('*')):
        if file.is_file():z.write(file,str(file.relative_to(destination.parent)))
with zipfile.ZipFile(archive) as z:
    bad=z.testzip()
    if bad:raise RuntimeError(f'Bad zip entry: {bad}')
    forbidden=['/Library/','/ProjectSettings/','/Packages/','DoNotShip','/Logs/','.cs','.blend','.fbx']
    for name in z.namelist():
        if any(part in name for part in forbidden):raise RuntimeError('Unexpected source/debug file: '+name)
digest=hashlib.sha256(archive.read_bytes()).hexdigest()
archive.with_suffix('.zip.sha256').write_text(digest+'  '+archive.name+'\n',encoding='ascii')
print(json.dumps({'folder':str(destination),'zip':str(archive),'bytes':archive.stat().st_size,'sha256':digest},ensure_ascii=False))
