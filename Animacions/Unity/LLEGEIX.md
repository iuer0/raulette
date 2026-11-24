# Animacions dels personatges per a Unity

> Es diuen `Raul_*` perquè es van fer sobre el model del Raül, però serveixen per a tots els personatges.

Fitxers generats a Blender amb `../exportar_unity.py` (no editar l'FBX a mà: es torna a generar).

| Fitxer | Què és |
|---|---|
| `Raul_Emmanillat.fbx` | El Raül (malla + ossos) i les esposes, tot animat en un sol clip `Raul_Emmanillat` (175 frames, 30 fps). |
| `Raul_Emmanillat.events.json` | Marcadors de Blender → animation events: `CLIC1` (f59), `CLIC2` (f65), `TIRADA` (f96 i f106). |
| `Raul_Fumar.fbx` | El Raül, el cigarret (filtre, paper que s'escurça, brasa que s'escala) i l'encenedor (amb flama), clip `Raul_Fumar` (165 frames). El fum el fa Unity amb partícules a l'event `FUM`. |
| `Raul_Fumar.events.json` | `ENCENEDOR` (f42), `ENCESA` (f48), `CALADA` (f52), `FUM` (f80), `APAGA` (f130). |
| `Editor/RaulAnimacionsImporter.cs` | Configura l'FBX en importar-lo (Generic, sense compressió, 8 ossos per vèrtex, clip i events). |
| `RaulAnimEvents.cs` | Component que rep els events (`onEvent` a l'Inspector o `Fired` des de codi). |

## Posar-ho al projecte (una vegada)

1. Copiar **tota aquesta carpeta** `Unity/` dins `Assets/` del projecte (p. ex. `Assets/Juego/Models/Personajes/Raul/`).
   L'FBX i el seu `.events.json` han d'anar junts, i l'`Editor/` ha de quedar dins la carpeta copiada.
2. Unity l'importa sol. Si l'FBX ja hi era abans que l'script: clic dret a l'FBX ▸ **Reimport**.
3. Arrossegar l'FBX a l'escena. A l'arrel: `Animator` amb un controller que tingui el clip `Raul_Emmanillat`,
   i el component `RaulAnimEvents` (per al so del clic de les esposes, etc.).

## Notes

- És **Generic**, no Humanoid: no es pot barrejar amb els clips de Mixamo del Raül del menú (`AC_Raul`), perquè
  l'esquelet és el de Blender (Rigify, ossos `DEF-*`). Les esposes són fills de l'arrel i també van al clip.
- Les esposes s'enganxen soles al Raül (no les toca). L'animació acaba amb el Raül emmanillat i quiet: per al torn perdut es pot aguantar l'últim frame.
- L'importador deixa fins a 8 ossos per vèrtex, però Unity només en fa servir tants com diu
  **Project Settings ▸ Quality ▸ Skin Weights** (per defecte "4 Bones"). Amb "Unlimited" els avantbraços es
  deformen igual que a Blender; amb "4 Bones" la diferència és petita però les anelles poden fregar la pell.
- **És la cara d'una persona real: no publicar el model enlloc sense permís.**
