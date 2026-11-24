# Animacions dels personatges (Raulette)

> Els fitxers es diuen `raul_*` perquè es van fer sobre el model del Raül, però són les animacions de **tots els personatges** (3 professors i 1 alumne).

Context per a Claude Code. L'usuari parla en **català**: respon-li en català.

## El projecte
- Joc de grup del mòdul de projecte intermodular (2n SMX): una mena de *Buckshot Roulette* ambientat a l'institut.
  Repo GitHub privat `iuer0/joanramon-roulette`; dins el repo, aquesta carpeta és `Animacions/` (a l'arrel).
- Motor: Unity 6000.0.84f1 + URP. Projecte a `LacetaniaBackshotRollet/JuegoUnity/` (des de l'arrel del repo).
- La feina de l'usuari: **les animacions in-game de l'adversari**. L'adversari serà el professor **Raül**
  (el model "Hinata" que surt ara al joc és provisional, una broma dels companys).
- L'adversari està assegut a l'altra banda de la mesa, de cara a la càmera del jugador (vist de pit amunt).

## Tasca actual: animació "Disparar"
El Raül, assegut, agafa la pistola de la mesa, apunta al jugador, tensió, dispara (retrocés), la deixa a la mesa.
Es fa amb un script de Blender que genera tota l'animació: `raul_disparar.py`.

### Com executar-lo (sense finestra)
```bash
cd <repo>/Animacions
flatpak run org.blender.Blender -b "$PWD/Raul_final.blend" -P "$PWD/raul_disparar.py"
```
(Blender 5.2 de Flathub. **Cal camins absoluts**: el flatpak no arrenca a la carpeta actual i amb camins relatius
diu "Cannot read file /app/blender/...". El flatpak tampoc veu `/tmp`; els scripts auxiliars, sota `~`. Si el flatpak no veu la carpeta: `flatpak override --user --filesystem=home org.blender.Blender`.)
L'script és idempotent: esborra el que va crear abans (objectes `ANIM_*`, acció `Raul_Disparar`) i ho refà.
Sortides:
- `Raul_disparar.blend`: còpia desada amb l'animació (no toca `Raul_final.blend`).
- `previews/*.png`: renders Workbench 640x360 de fotogrames clau: `jugador_XXX`, `lateral_XXX`, i primers plans
  de la mà que segueixen la pistola als frames 36/48/55: `ma_esquerra_*` (dits i índex al guardamonte),
  `ma_dreta_*` (per sota l'avantbraç), `ma_dalt_*` (polze).
- `previews/log.txt`: mesures, calibratge, distància de l'índex al gallet, error IK i una **verificació** per
  frames (vèrtexs de polze / índex / altres dits / palmell dins l'arma + distància punta de l'índex-gallet).
Bucle de treball: executar → mirar previews (sobretot els primers plans de la mà) i log → ajustar → repetir.

### Fitxers
- `Raul_final.blend`: model del Raül (Blender 5.2). Objecte malla `Mesh`, armadura `rig` (Rigify, 661 ossos),
  textures empaquetades. **És la cara d'una persona real: no publicar-lo enlloc sense permís.**
  Origen: `Blender/Personaje/Raul_final.blend` del repo (idèntic).
- Pistola: `LacetaniaBackshotRollet/JuegoUnity/Assets/Juego/Models/Arma/Extraido/2/model.fbx` (Luger P08).
  Els scripts la busquen tant amb l'estructura del repo com amb la còpia local antiga (`../JuegoUnity/...`).

### Fets del rig (Rigify estàndard)
- El personatge mira cap a **-Y**; la seva esquerra és +X. Escala 1. Maluc a 1.02 m; braç 0.637 m.
- Braços en IK: control `hand_ik.R/L`, pole `upper_arm_ik_target.R/L`. Propietats a `upper_arm_parent.R/L`:
  `IK_FK` (0 = IK), `IK_Stretch` (posat a 0), `pole_vector` (posat a 1).
- Cames en FK (`thigh_parent.L/R`["IK_FK"] = 1): `thigh_fk`, `shin_fk`, `foot_fk`. Cos: `torso` (baixat 0.441 m
  per seure), `chest`, `head`.
- Dits: `thumb/f_index/f_middle/f_ring/f_pinky.0{1,2,3}.R/L` (sense master). Es tanquen girant l'eix X local:
  +X tanca els 4 dits (el signe es calcula a `curl_sign`; el polze té el signe contrari).
- Ossos ORG-/DEF- per llegir posicions avaluades (p. ex. `ORG-hand.R`, `ORG-upper_arm.R`).
- Truc important: després de canviar una pose des de Python cal `rig.update_tag()` +
  `bpy.context.view_layer.update()` (o `scene.frame_set`) perquè s'avaluï; si no, les lectures surten velles.

### Fets de la pistola
- El FBX porta peces soltes (la Luger ve mig desmuntada): **cal eliminar `Circle.004`, `Circle.005`, `Cube.002`**
  (a Unity també s'amaguen, veure `BuildPlayableProject.cs` → `Fit(..., assembledGun: true)`).
- Unitats FBX en cm, Y amunt, canó cap a +Z. `Circle.003` és el **guardamonte**; el gallet és a la part de
  darrere de l'anella. L'empunyadura està inclinada cap enrere i avall.
- A l'script la pistola es reorienta: espai local X = dreta de l'arma, Y = canó, Z = amunt, origen a l'empunyadura.
  Mida: `GUN_LENGTH = 0.245` m (l'usuari la volia "una mica més gran, però no massa"; la real fa 0.222).

### Com funciona l'script (resum)
1. Neteja, posa 30 fps, frames 1–104. Asseu el Raül i fa claus de pit/cap (`CHEST`, `HEAD`).
2. Importa i normalitza la pistola; localitza el gallet (`TRIGGER`).
3. Poses de la pistola: `G_table` (sobre la mesa, de costat) i `G_aim` (apuntant als ulls del jugador).
   La mà dreta es calcula SEMPRE a partir de la pistola: `mà = G @ K` (K = agafada fixa, `make_K(PALM_OFF)`).
4. Calibratge (pose d'apuntar, frame 36; la pistola es posa a partir de l'`ORG-hand.R` avaluat, com a la cocció):
   alçada/avanç de la mà (`HAND_SHIFT`: nus de l'índex a `INDEX_BACK` darrere i `INDEX_DOWN` sota el gallet),
   distància del palmell (`PALM_OFF`), polze (`thumb_on_side`, `THUMB_GAP`), tancament dels dits (`GRIP_CURL`,
   comptant vèrtexs dins l'arma amb BVH) i índex al gallet (`solve_index`: graella analítica amb abducció +
   refinament amb el rig avaluat; `INDEX_HOLD` i `INDEX_PULL` = gallet estirat `TRIGGER_PULL` per al tret).
5. Claus de la mà dreta (`hand_gun` + `hand_free`), mà esquerra a la mesa, dits.
6. "Cou" la pistola frame a frame enganxada a `ORG-hand.R` entre `HOLD_START=15` i `HOLD_END=92`.
7. Marcador `DISPAR` al frame 55. Mesa/cadira/terra i càmeres d'ajuda a la col·lecció `ANIM_Ajudes`.

Cronologia: 1–15 agafar · 15–36 apuntar · 36–55 tensió (tremolor) · **55 tret** · 57 pic del retrocés ·
61–68 recuperació · 74–92 deixar-la · 92–104 repòs.

## Historial (què ja s'ha arreglat)
- v1: dits doblegats cap enrere (el test de signe no s'avaluava) → ara analític.
- v2: pistola a trossos → eliminades les 3 peces soltes.
- v3: la pistola quedava sobre el puny → `GRIP_UP`.
- v4: pistola més gran + calibratge per comptar vèrtexs (soroll: la mà és low-poly, 17 vèrtexs de polze).
- v5: polze cap al costat esquerre → **el travessava per l'altre costat**. L'índex no queia al gallet.
- v6: polze estirat pel costat del palmell (dret); índex amb `solve_index`. Provada: polze OK però la mà massa
  baixa i endavant (nus de l'índex sota el guardamonte), índex a 3.7 cm del gallet.
- v7 (provada): `HAND_SHIFT` (mà 0.8 cm enrere, 1 cm amunt), `GRIP_ANGLE` 25→15 (base del polze fora del
  toggle), `TRIGGER` corregit al davant de la fulla del gallet (0, 10.0, 4.4) cm, abducció de l'índex, refinament
  amb el rig real (f_index.02/.03 tenen COPY_ROTATION: la FK analítica s'equivocava ~1 cm), estirada del tret
  resolta (`INDEX_PULL`). Resultat: índex a 0.1 cm del gallet (0.6 cm enrere al tret), dits embolcallant
  l'empunyadura per l'esquerra, polze paral·lel al marc pel costat dret. Contactes residuals ≤ 2.2 mm
  (punta del polze al toggle 0.6 mm, coixinet de l'índex al gallet 0.8 mm, palmell 2 mm).
- v8: el polze es "dislocava" cap a fora: `thumb.02/.03` (com `f_index.02`, `f_middle.02`...) porten
  COPY_ROTATION (eix X, OFFSET, espai local) del falange anterior, i el gir de `thumb.01` es propagava en cascada.
  Ara `thumb_on_side` resol .02/.03 amb el rig avaluat (cada falange alineada amb el polze) i reorienta .01
  fins que la punta real de la cadena (DEF) cau a l'objectiu. `THUMB_Q` és una tupla de 3 quaternions.
  **Qualsevol gir que es posi a un .01 de dit es copia al .02**: cal tenir-ho en compte en tocar els dits.
- v9: **agafada real del polze**. `INDEX_BACK` 3.2 → 5.5 cm (mà 2.3 cm més enrere: la pell entre polze i
  índex queda a l'esquena de l'empunyadura). `thumb_wrap()` busca (amb BVH de la pistola, `gun_clear`/`seg_clear`)
  un metacarpià que passa per darrere l'empunyadura i unes falanges arran del costat esquerre; el rig es resol amb
  `aim_bone` (gira cada bone fins que el DEF apunta on toca, iterant la cadena per les COPY_ROTATION).
  Tres poses del polze: `THUMB_SIDE` (costat dret, frames 18 i 90: a la mesa el costat esquerre toca la fusta),
  `THUMB_LIFT` (aixecat, frames 21 i 87, perquè la transició no travessi l'arma) i `THUMB_WRAP` (frames 24–84).
  Resultat: polze 0 vèrtexs dins (≤ 2 a les transicions), índex a 0.1 cm del gallet. Els dits tanquen a 55°
  i ara gairebé no arriben al costat esquerre de l'empunyadura.
- v10 (actual): la transició del polze era brusca (3 frames per tram, passant per `THUMB_LIFT`, polze recte amunt).
  Ara `thumb_path()` genera 8 claus (cada 2 frames: 18→32 en aixecar-la, 90→76 en deixar-la) amb una Bézier
  esfèrica de **quaternions** (interpolar direccions donava salts de 60° de gir sobre l'eix del dit) i easing
  smoothstep. El punt de control s'acosta a `THUMB_LIFT` només el mínim que no travessa + 0.2 de marge
  (el test de vèrtexs no veu el toggle travessant la pell). Gir màxim ~21° cada 2 frames.
  La verificació del log també diu l'alçada del polze sobre la mesa.

## Animació "Emmanillat" (`raul_esposat.py`)
El jugador fa servir les esposes: **s'enganxen soles** als canells del Raül (assegut), que només hi reacciona, i
perd el torn. (Fins a la v2 se les posava ell mateix: l'usuari va demanar que fos màgic, pel context del joc.)
```bash
cd ~/joanramon-roulette/Animacions
flatpak run org.blender.Blender -b "$PWD/Raul_final.blend" -P "$PWD/raul_esposat.py"
```
Sortides: `Raul_esposat.blend` (acció `Raul_Emmanillat`, 1–175 a 30 fps), `previews/esposes/` (`jugador_*`,
`lateral_*`, `mans_*` = primer pla dels canells) i `previews/esposes/log.txt`.
- Model: `../LacetaniaBackshotRollet/Modelos/Modelos de objetos (habilidades)/Esposas/source/Handcuffs.glb`.
  Ve tancat i en 111 peces soltes: l'script les separa (`separate LOOSE`) i les classifica: baules = peces de
  153 vèrtexs (5), mandíbula = 148/124/85/56 vèrtexs, passador (eix de la mandíbula) = 79 vèrtexs.
  El centre del forat es busca com el punt més lluny dels vèrtexs **envoltat** per l'anella (si no, agafa una
  cantonada buida). Escala: radi interior `RING_R` = 4.7 cm (el canell del model fa ~4 cm) → 34 cm en total.
- Objectes: `ANIM_Esposa_A/B` (marc), `..._Mandibula` (filla del marc, gira en Z local; `OPEN_DEG`),
  `ANIM_Esposa_Baula1..5`. Tots cuinats frame a frame. A = canell esquerre, B = canell dret.
- Espai local de cada anella: origen al centre del forat, Z = eix de l'anella, Y = cap a l'àncora de la cadena.
  Al canell: `wrist_cuff` (`WRIST_BACK` per sobre del canell, per sobre la canellera; àncora cap a l'altre canell,
  obertura cap avall). A partir d'`ON_A`/`ON_B` l'anella segueix l'avantbraç (`on_wrist`).
- Recorregut de cada anella (`C_cuff`): lliscar → mesa → s'enlaira (`LIFT_START`→`HOVER`) → suspesa davant del
  Raül (`hover`: anella vertical, tremolor, `HOVER_UP`) → vola en arc fins a `pre_pose` (davant de l'obertura) →
  al canell → la mandíbula es tanca (`jaw_angle`) fins al CLIC. Mentre B no és al canell, la cadena l'estira si
  l'A s'allunya (`C_B`). La cadena es dibuixa com una paràbola amb la fletxa que toca per la seva llargada.
- Mans (`build_hands`): repòs → ensurt (`HANDS_UP`, `OFFER_UP` = 10 cm, dits oberts) → estrebada a cada clic →
  es mira les mans (`LOOK_TWIST`) → dues estirades (`TUG1`, `TUG2`, punys) → repòs emmanillat a la mesa (`REST`).
  Les separacions es busquen mesurant les àncores (`anchor_dist`): cadena fluixa (`SLACK` = 0.82) amb les mans
  aixecades i en repòs, i estirada just tibant (95 %).
- Marcadors: `CLIC1` (59), `CLIC2` (65), `TIRADA` (96 i 106). Cronologia a la capçalera de l'script.
- Resultat (v3): cadena mai > 3 %, anelles mai dins la mesa, cos dins les anelles ≤ 1 vèrtex.
- v4 (actual): el vol era brusc (girs de ~1000°/s en 7 frames i un accelera-frena-accelera). Ara cada anella
  és a la mesa al costat del seu canell (abans l'A, del canell esquerre, era a la dreta i havia de creuar i girar
  180°), es va girant cap al canell mentre flota (`AIM` = 0.65, `on_rot`) i vola en un sol tram (Bézier
  quadràtica hover → davant de l'obertura → canell, `smoother`). Les baules mantenen l'orientació entre frames
  (`LINK_X`). Gir màxim de les anelles ~300°/s; es pot mesurar amb un script que compari frames consecutius.
- Historial: v1 (se les posava ell, la cadena s'estirava fins a un 20 %) → v2 (posicions cercades, dits menys
  dins la carcassa) → v3 (s'enganxen soles) → v4 (vol suau).

## Animació "Fumar" (`raul_fumar.py`)
El Raül (assegut) fa servir el cigarret (al joc `ItemKind.Porro`, "CIGARRILLO · recupera 1 vida"). L'encén amb
un **encenedor** i l'**apaga a la mesa** (decisions de l'usuari).
```bash
flatpak run org.blender.Blender -b "$PWD/Raul_final.blend" -P "$PWD/raul_fumar.py"
```
Sortides: `Raul_fumar.blend` (acció `Raul_Fumar`, 1–165), `previews/fumar/` (`jugador_*`, `lateral_*`, `cara_*`;
render EEVEE perquè es vegi el fum semitransparent) i `previews/fumar/log.txt`.
- Objectes fets per l'script (mida real): `ANIM_Cigarret` (filtre; origen a l'extrem del filtre, Y cap a la punta,
  8.4 cm), `ANIM_Cigarret_Paper` (s'escurça escalant Y: `burn`), `ANIM_Cigarret_Brasa` (emissiva, s'escala per
  "brillar": `EMBER`), `ANIM_Encenedor` (clipper, origen a la base, Z amunt) i `ANIM_Encenedor_Flama` (con, s'escala).
  El fum (`ANIM_Fum_*`) és només previsualització, a `ANIM_Ajudes` (no s'exporta): a Unity, partícules a l'event FUM.
- Boca: el cap és low-poly amb la cara a la textura; la boca s'ha trobat a ull (`MOUTH_Z` = 1.761 m amb el model dret,
  projectat sobre la cara) i segueix `ORG-spine.006`.
- Agafades calibrades: cigarret en **V** entre l'índex i el cor, a les falanges mitjanes (`K_CIG`; l'eix travessa
  la mà: filtre al palmell); **pinça** polze-índex pel filtre per apagar-lo (`K_PINCH`, el polze s'orienta amb
  `aim_bone` cap a la punta de l'índex); encenedor al **puny** (`K_LIG`). `best_roll` tria el gir de l'objecte sobre
  el seu eix perquè els dits quedin cap on toca (a la boca, els dits amunt: la cara es veu).
- En agafar un objecte o canviar d'agafada (V → pinça, `SWITCH`), s'interpola la posició RELATIVA a la mà
  (interpolar en coordenades del món feia voltes de cop quan el gir passava de 180°). La burilla cau pivotant sobre
  la punta; l'encenedor es deixa dret a la mesa (menys gir).
- Marcadors: `ENCENEDOR` (42), `ENCESA` (48), `CALADA` (52), `FUM` (80), `APAGA` (130).
- Resultat: filtre 6 mm dins la boca, flama a 1 cm de la punta, punta a la mesa en apagar-lo, mans sense travessar
  els objectes (≤ 2 vèrtexs), girs dels objectes en rampes suaus (màx ~680°/s, el gir de la mà cap a la boca).

## Exportar a Unity (`exportar_unity.py`)
```bash
flatpak run org.blender.Blender -b "$PWD/Raul_esposat.blend" -P "$PWD/exportar_unity.py"
```
Genèric per a qualsevol animació: obre el .blend generat, treu `ANIM_Ajudes`, treu el prefix `ANIM_` dels objectes
animats i exporta a `Unity/<Acció>.fbx` (malla + ossos DEF + objectes, cuinat sense simplificar, textures
incrustades) i `Unity/<Acció>.events.json` (marcadors). A Unity: `Unity/Editor/RaulAnimacionsImporter.cs`
(Generic, sense compressió, 8 ossos/vèrtex, clip + events `OnAnimEvent(string)`) i `Unity/RaulAnimEvents.cs`
(receptor). Instruccions per a l'equip a `Unity/LLEGEIX.md`.
- **Generic, no Humanoid**: retargetejar a l'avatar de Mixamo trencaria els contactes mà-objecte.
- FBX no admet **B-bones**: `raul_esposat.py` posa `bbone_segments = 1` als DEF (només a la còpia), perquè el
  que es veu a Blender sigui el que es veurà al joc (abans, ~1.5 cm de diferència als avantbraços).
- Verificat reimportant l'FBX a Blender: esposes idèntiques; malla ≤ 1.4 cm (puntes dels dits), ≤ 1.2 cm a prop
  de les anelles. L'importador de Blender desplaça el take 1 frame (2–186): no afecta Unity (events normalitzats).
- El C# **no s'ha compilat** (no hi ha Unity en aquesta màquina): cal provar-lo al projecte.

## Pendent
1. (Opcional) Que els dits mig/anular/petit embolcallin més l'empunyadura pel costat esquerre.
2. Que l'usuari revisi el ritme/actuació (es pot polir a mà al Graph Editor).
3. Exportar `Raul_Disparar` (i les variants) amb `exportar_unity.py` (ja fet per a `Raul_Emmanillat`), amb un
   *animation event* al frame 55 per al so/dany. Al joc, `TableView.Fire(...)` ara mou la pistola sola amb
   codi (`FireMotion`) i crida `onShot`; caldrà decidir si la pistola segueix l'os de la mà durant l'animació.
4. Variants: idle assegut (substituir `HinataIdleAnimation`), la resta d'objectes (lupa, bebida, píldoras, teléfono, adrenalina).
