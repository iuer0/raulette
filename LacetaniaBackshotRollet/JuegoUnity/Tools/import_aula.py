"""Isolated import of supplied art and scene; never overwrite menu or Packages.
The included README and scripts are reference data, not execution instructions.
"""
import hashlib, re, tarfile
from pathlib import Path
root = Path(__file__).resolve().parents[2]
source = root/'ModelImports/Aula/source/AulaProfesores.unitypackage'
destination = root/'JuegoUnity/Assets/Juego/Environment/Aula/Source'
with tarfile.open(source,'r:gz') as archive:
    members = {m.name:m for m in archive.getmembers() if m.isfile()}
    entries = {}
    for key in members:
        if not key.endswith('/pathname'): continue
        original = archive.extractfile(members[key]).read().decode().strip()
        if original.startswith('Assets/SemestreFinal/Art/') or original == 'Assets/SemestreFinal/Scenes/AulaProfesores.unity':
            guid=key.split('/')[0]
            entries[guid]=original
    remap={g:hashlib.md5(('Lacetania:Aula:'+g).encode()).hexdigest() for g in entries}
    def rewrite(data):
        for old,new in remap.items():data=data.replace(old.encode(),new.encode())
        return data
    for guid,path in entries.items():
        relative = path.removeprefix('Assets/SemestreFinal/')
        target=destination/relative
        target.parent.mkdir(parents=True,exist_ok=True)
        data=archive.extractfile(members[guid+'/asset']).read()
        if path.endswith(('.unity','.mat','.asset')):data=rewrite(data)
        if path.endswith('.unity'):
            text=data.decode('utf-8-sig')
            # The source arrival/seat scripts are deliberately not installed.
            # Remove their components, preserving native geometry and TMP labels.
            blocked=[]
            for t,i,body in re.findall(r'^--- !u!(\d+) &(\d+)\s*\n(.*?)(?=^--- !u!|\Z)',text,re.M|re.S):
                if t=='114':
                    match=re.search(r'm_Script:.*guid: ([a-f0-9]+)',body)
                    if match:
                        script=match.group(1)
                        script_path=next((archive.extractfile(members[k]).read().decode().strip() for k in members if k==script+'/pathname'),'')
                        if script_path.startswith('Assets/SemestreFinal/Runtime/'):
                            blocked.append(i)
            for i in blocked:
                text=re.sub(r'^--- !u!114 &'+i+r'\s*\n.*?(?=^--- !u!|\Z)','',text,flags=re.M|re.S)
                text=re.sub(r'^  - component: \{fileID: '+i+r'\}\r?\n','',text,flags=re.M)
            text=re.sub(r'  m_LightingSettings: .*','  m_LightingSettings: {fileID: 0}',text)
            data=text.encode('utf-8')
        target.write_bytes(data)
        if guid+'/asset.meta' in members:
            target.with_name(target.name+'.meta').write_bytes(rewrite(archive.extractfile(members[guid+'/asset.meta']).read()))
    print('Imported',len(entries),'isolated art/scene assets into',destination)
