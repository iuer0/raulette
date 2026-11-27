# Manual de desarrollo para Raulette por iuer0

> Videojuego por turnos inspirado en *Buckshot Roulette*, ambientado en el **Institut Lacetània** de noche.
> El nombre juega con *roulette* y **Raúl**, el profesor que se sienta al otro lado de la mesa.
> Proyecto del módulo de **Proyecto Intermodular** · 2.º de CFGM SMX · curso 2026‑2027.

Dos jugadores se sientan frente a frente en la **sala de profesores** y se juegan la partida con una pistola, balas reales y de fogueo, y objetos con efectos. El rival de la mesa es un **personaje del instituto** modelado en 3D: hay cuatro, tres profesores y un alumno.

| | |
|---|---|
| **Motor** | Unity **6000.0.84f1** (Unity 6) + URP |
| **Modelado y animación** | Blender **5.x** (rig Rigify) · Mixamo |
| **Plataforma** | Windows (PC), teclado/ratón y mando |
| **Jugadores** | 2, por turnos en el mismo ordenador |

> [!WARNING]
> **El juego se está volviendo a subir (27/11/2026).** La carpeta `LacetaniaBackshotRollet/` (proyecto de Unity, build y recursos del juego) se ha retirado del repositorio para subir de nuevo el juego completo. Hasta entonces, las secciones 2, 4 y 5.2 describen archivos que todavía no están. La versión anterior sigue en el historial de Git (commit `7bb96b9`).

---

## Índice

1. [El juego](#1-el-juego)
2. [Empezar rápido](#2-empezar-rápido)
3. [Estructura del repositorio](#3-estructura-del-repositorio)
4. [El proyecto de Unity por dentro](#4-el-proyecto-de-unity-por-dentro)
5. [Flujos de trabajo](#5-flujos-de-trabajo)
6. [Trabajar con Git en este repositorio](#6-trabajar-con-git-en-este-repositorio)
7. [Equipo y autoría](#7-equipo-y-autoría)
8. [Contenido sensible y derechos](#8-contenido-sensible-y-derechos)
9. [Estado y tareas pendientes](#9-estado-y-tareas-pendientes)

---

## 1. El juego

**Flujo de una partida:** menú principal → fundido a negro → llegada en primera persona a la sala de profesores (el profesor aplaude de espaldas, gira la silla y espera) → el jugador se sienta → partida.

**Reglas**

- Hasta **tres rondas** con 2, 4 y 6 vidas. Gana quien gane dos rondas.
- Cada carga tiene entre **4 y 8 balas**, con al menos una real y una de fogueo. Se anuncia cuántas hay de cada tipo.
- Disparar un **fogueo a uno mismo** conserva el turno; cualquier otro disparo lo cede.
- Al recargar, cada jugador recibe hasta **dos objetos** nuevos (máximo ocho).

**Objetos**

| Objeto | Efecto |
|---|---|
| Adrenalina | Roba y usa al momento un objeto del rival |
| Bebida | Expulsa y revela la bala actual |
| Esposas | El rival pierde su próximo turno |
| Lupa | Revela la bala actual al jugador activo |
| Píldoras | 50 %: cura hasta dos vidas · 50 %: pierde una |
| Teléfono | Revela una bala futura al azar |
| Porro / cigarro | Recupera una vida |

**Controles:** clic en el arma de la mesa y después en el rival o en la cruz de tu lado para disparar · clic en tus objetos para usarlos · **Espacio** para pasar el turno · **Escape** para volver al menú · **R** para la revancha.

Reglas y controles completos: `LacetaniaBackshotRollet/JuegoUnity/README.md` *(se vuelve a subir con el juego)*.

---

## 2. Empezar rápido

### Jugar (sin Unity)

Ejecutar **`LacetaniaBackshotRollet/JuegoWindows/Raulette.exe`** (Windows).
Es la última compilación subida al repositorio; puede ir por detrás del código.

### Abrir el proyecto en Unity

1. Instalar **Unity 6000.0.84f1** desde Unity Hub (es la versión del equipo; con otra versión Unity reimporta todo y puede romper cosas).
2. Unity Hub ▸ **Add ▸ Add project from disk** ▸ elegir **`LacetaniaBackshotRollet/JuegoUnity/`**.
3. Pulsar **Play**: empieza siempre en el menú principal.
   - Para probar solo una escena: desmarcar **Semestre Final ▸ Play empieza en el menú** y abrir la escena.
   - La llegada al aula se salta con Espacio, Enter o Escape.

> Si algo sale **rosa**, el proyecto no está usando URP. Si **no salen textos**, falta **Window ▸ TextMeshPro ▸ Import TMP Essential Resources**.

### Abrir los modelos y animaciones

Blender **5.x** (los `.blend` son de Blender 5.2; con versiones anteriores pueden no abrirse). En Linux, la de Flathub: `flatpak install flathub org.blender.Blender`.

---

## 3. Estructura del repositorio

```
joanramon-roulette/
├── README.md                     ← este archivo
├── .gitignore
│
├── LacetaniaBackshotRollet/      ← EL JUEGO (proyecto Unity + recursos fuente + build) · ⚠️ retirado el 27/11/2026, pendiente de volver a subir
│   ├── JuegoUnity/               ← proyecto de Unity: ábrelo desde aquí
│   ├── JuegoWindows/             ← build jugable (Raulette.exe)
│   ├── Modelos/                  ← modelos fuente: arma, balas, objetos de habilidades
│   ├── ModelImports/             ← modelos de terceros importados (y su script de conversión)
│   ├── Musica/  Sonidos/         ← banda sonora (Marc) y efectos de sonido
│   ├── Menu/                     ← copia antigua del menú (ver §9)
│
├── Animacions/                   ← animaciones de gameplay de los personajes, hechas por script (Blender → Unity)
│   ├── raul_*.py                 ← un script por animación (genera el .blend; se llaman raul_* pero sirven para todos los personajes)
│   ├── Raul_*.blend              ← resultados con la animación
│   ├── exportar_unity.py         ← exporta una animación a FBX + eventos
│   ├── Unity/                    ← FBX exportados + scripts para importarlos en Unity
│   ├── previews/                 ← renders de comprobación de cada animación
│   └── icones/                   ← iconos de Raúl (render_icona.py)
│
├── Blender/                      ← archivos de trabajo de Blender
│   ├── Personaje/                ← personajes (3 profesores y 1 alumno) de Isaac: Raúl, Guille, JoanRa, Albert (.blend + FBX para Mixamo)
│   ├── Vista_Jugador/            ← el aula con la cámara exacta del jugador (para animar)
│   ├── Objetos/                  ← animaciones de objetos: lupa, Monster, píldoras, teléfono
│   └── Referencias/Fotos reales/ ← fotos de referencia de los personajes (ver §8)
│
├── Docs/                         ← documentación del proyecto
│   ├── AUTORIA.md                ← quién ha hecho qué
│   └── escenario-aula-profesores.md ← diseño del aula (planta, luces, cámaras)
│
├── Media/                        ← material para la web y la presentación
│   ├── Pagina/                   ← fotos y vídeos de la página del proyecto
│   ├── Capturas/Inicio/          ← capturas de los primeros prototipos
│   ├── Capturas/QA/              ← capturas de pruebas del juego
│   ├── Videos/QA/                ← vídeos de pruebas del juego
│   └── EmojisDiscord/            ← emojis para el servidor de Discord del equipo
│
└── Paquetes/
    └── SemestreFinal_v10/        ← paquete del menú v10 tal como se entregó (ya integrado en el juego)
```

### Qué hay en cada carpeta

| Carpeta | Contenido | Documentación propia |
|---|---|---|
| `LacetaniaBackshotRollet/JuegoUnity/` | Proyecto de Unity completo (`Assets/`, `Packages/`, `ProjectSettings/`) | `README.md` |
| `LacetaniaBackshotRollet/JuegoWindows/` | Build de Windows lista para jugar | — |
| `LacetaniaBackshotRollet/Modelos/` | Modelos originales de arma, balas y objetos (adrenalina, esposas, teléfono, bebida, cigarrillos, lupa, píldoras) | — |
| `Animacions/` | Scripts de Blender que generan las animaciones de gameplay de los personajes y su exportación a Unity | [`Unity/LLEGEIX.md`](Animacions/Unity/LLEGEIX.md), [`CLAUDE.md`](Animacions/CLAUDE.md) |
| `Blender/Personaje/` | Modelos finales de los personajes (tres profesores y un alumno) con rig, y FBX preparados para Mixamo | [`AUTORIA.md`](Blender/Personaje/AUTORIA.md) |
| `Blender/Vista_Jugador/` | Aula + cámara del jugador para animar viendo lo que verá el jugador | [`LEEME.md`](Blender/Vista_Jugador/LEEME.md) |
| `Blender/Objetos/` | `.blend` de animaciones de objetos: `AnimacionLupa`, `AnimacionMonster`, `AnimacionPildoras`, `Telefono` | — |
| `Docs/` | Autoría y diseño del escenario | [`AUTORIA.md`](Docs/AUTORIA.md), [`escenario-aula-profesores.md`](Docs/escenario-aula-profesores.md) |
| `Media/` | Imágenes y vídeos para la web y la presentación, capturas y vídeos de pruebas (QA) y emojis de Discord | — |
| `Paquetes/SemestreFinal_v10/` | Menú + sala de profesores v10 como paquete independiente | [`INSTRUCCIONES.md`](Paquetes/SemestreFinal_v10/INSTRUCCIONES.md) |

---

## 4. El proyecto de Unity por dentro

Dentro de `LacetaniaBackshotRollet/JuegoUnity/Assets/` hay dos bloques:

| Carpeta | Qué es |
|---|---|
| `SemestreFinal/` | **Menú principal** y **llegada a la sala de profesores** (escenas `MainMenu` y `AulaProfesores`), Raúl animado con Mixamo, iluminación y sonido. Código en `Runtime/` (Menu, Gameplay, Core, Audio, Lighting, Interaction) y herramientas en `Editor/` |
| `Juego/` | **La partida** (escena `Juego`): lógica, mesa, arma, objetos y audio. Código en `Scripts/`, generadores en `Editor/`, recursos en `Models/`, `Audio/`, `Materials/`, `Prefabs/`, `Textures/` |

**Escenas, en orden de juego:** `SemestreFinal/Scenes/MainMenu` → `SemestreFinal/Scenes/AulaProfesores` → `Juego/Scenes/Juego`.

**Scripts principales de la partida** (`Assets/Juego/Scripts/`)

| Script | Para qué |
|---|---|
| `MatchState.cs` | Reglas: rondas, vidas, cargas, turnos y objetos |
| `TableView.cs` | Lo que se ve en la mesa: arma, balas, objetos y animaciones de disparo |
| `GameScreen.cs` | Interfaz de la partida y flujo de turnos |
| `TableCameraRig.cs` | Cámara de la mesa |
| `WorldHotspot.cs` | Objetos clicables en 3D |
| `GameAudio.cs` | Música y efectos |
| `PlayerHitEffect.cs`, `SelfHitOverlay.cs`, `MuzzleParticles.cs`, `LampFlicker.cs` | Efectos visuales |
| `MenuConnection.cs` | Enlace con el menú |

Mapa del código del menú: [`Paquetes/SemestreFinal_v10/INSTRUCCIONES.md`](Paquetes/SemestreFinal_v10/INSTRUCCIONES.md).

### ⚠️ Escenas generadas por código

Las escenas se construyen con scripts de `Editor/`. **Si se edita una escena a mano y después se vuelve a generar, los cambios manuales se pierden.**

| Escena | Se genera con |
|---|---|
| `MainMenu` | **Semestre Final ▸ Build Main Menu Scene** |
| `AulaProfesores` | **Semestre Final ▸ Build Aula Profesores (propuesta)** |
| `Juego` | **Lacetania ▸ Generar juego jugable** (y **Lacetania ▸ Validar juego**) |

Recomendado: hacer los cambios en el script generador y volver a generar. Si una escena se edita a mano, no volver a usar su generador.

**Compilar la versión de Windows:** **Lacetania ▸ Compilar Windows** (sale en `JuegoWindows/`).

---

## 5. Flujos de trabajo

### 5.1 Personajes

```
Fotos de referencia ──► Blender (modelo + rig Rigify) ──► FBX para Mixamo ──► Mixamo (animaciones) ──► Unity
   Blender/Referencias/     Blender/Personaje/*_final.blend   *_Mixamo.fbx                                Assets/SemestreFinal/Art/Characters/
```

Personajes disponibles en `Blender/Personaje/`: **Raúl**, **Guille**, **JoanRa** y **Albert** (tres profesores y un alumno). Los cuatro están modelados por **Isaac | MasterMind** a partir de sus fotografías de referencia, sobre una malla base CC0. Detalle en [`Blender/Personaje/AUTORIA.md`](Blender/Personaje/AUTORIA.md).

### 5.2 Animaciones de los personajes en la mesa (`Animacions/`)

Las animaciones de gameplay (disparar, recámara vacía, dispararse, esposado, fumar) se **generan con scripts de Python** para Blender, así se pueden rehacer y ajustar sin perder trabajo.

> Los archivos se llaman `raul_*` / `Raul_*` porque se hicieron sobre el modelo de Raúl, pero son **las animaciones de todos los personajes**.

| Script | Animación | Resultado |
|---|---|---|
| `raul_disparar.py` | Coge la pistola, apunta al jugador, dispara y la deja | `Raul_disparar.blend` |
| `raul_disparar_buit.py` | Igual, pero la bala es de fogueo / la recámara está vacía | `Raul_disparar_buit.blend` |
| `raul_dispararse.py` / `raul_dispararse_buit.py` | Se apunta a sí mismo (bala real / vacía) | `Raul_dispararse*.blend` |
| `raul_esposat.py` | Le ponen las esposas | `Raul_esposat.blend` |
| `raul_fumar.py` | Se enciende un cigarro y lo apaga en la mesa | `Raul_fumar.blend` |
| `render_icona.py` | Iconos de Raúl | `icones/` |

**Ejecutar un script** (desde la carpeta `Animacions/`, sin abrir la ventana de Blender):

```bash
flatpak run org.blender.Blender -b Raul_final.blend -P raul_disparar.py
```

Cada script crea el `.blend` con la animación y deja renders de comprobación en `previews/`. Los scripts encuentran solos la pistola y las esposas dentro de `LacetaniaBackshotRollet/`.

**Pasarla a Unity:**

```bash
flatpak run org.blender.Blender -b "$PWD/Raul_fumar.blend" -P "$PWD/exportar_unity.py"
```

Genera `Unity/<Animación>.fbx` y `Unity/<Animación>.events.json` (los marcadores de la línea de tiempo, como `DISPAR`, se convierten en *animation events*). Instrucciones de importación en [`Animacions/Unity/LLEGEIX.md`](Animacions/Unity/LLEGEIX.md).

### 5.3 Animar viendo lo que ve el jugador

`Blender/Vista_Jugador/Vista_Jugador_Raul.blend` tiene el aula y la **cámara exacta del jugador sentado**. Se trae el personaje animado con *File ▸ Append* y se anima mirando por esa cámara. Detalles en [`LEEME.md`](Blender/Vista_Jugador/LEEME.md).

---

## 6. Trabajar con Git en este repositorio

### Clonar

El repositorio pesa **~1,6 GB** (sobre todo el proyecto de Unity y la build).

```bash
git clone https://github.com/iuer0/joanramon-roulette
```

Si solo necesitas una parte (por ejemplo, las animaciones), puedes bajar solo esa carpeta:

```bash
git clone --filter=blob:none --no-checkout https://github.com/iuer0/joanramon-roulette
cd joanramon-roulette
git sparse-checkout set --cone Animacions Blender/Personaje
git checkout main
```

Como el repositorio es privado, Git pide usuario y un **token de acceso** de GitHub (no la contraseña).

### Normas del equipo

1. **`git pull` antes de empezar** y antes de hacer `push`: somos varios subiendo a `main`.
2. **Commits pequeños y con mensaje claro** (`Raúl: animación de fumar`, no `.`).
3. **Cada cosa en su carpeta** según la [estructura](#3-estructura-del-repositorio). Nada suelto en la raíz.
4. En Unity, los **`.meta` siempre van con su archivo**: si se mueve o borra un asset, hacedlo desde Unity, no desde el explorador.
5. **No subir** lo que ya ignora `.gitignore`: `Library/`, `Temp/`, `Logs/`, `*.log`, copias `*.blend1`, archivos del IDE.
6. **Archivos grandes:** GitHub rechaza archivos de más de **100 MB** y avisa a partir de 50 MB. Comprimid texturas o subidlas a otro sitio si es necesario.
7. Subir por la web (*Add file ▸ Upload files*) sirve para cosas sueltas (máximo 100 archivos y 25 MB por archivo), pero respetad igualmente las carpetas.

---

## 7. Equipo y autoría

| Persona | Rol principal |
|---|---|
| **Isaac** (*MasterMind*) | Dirección artística; menú principal y escena de llegada; **modelos de los cuatro personajes** (Raúl, Guille, JoanRa y Albert); integración |
| **Ayman** | **Desarrollador principal del juego** (junto con Bernat): base, estructura y funcionalidades de la partida |
| **César** | **Documentación del desarrollo** del videojuego en una página web |
| **Marc Canal** ([`iuer0`](https://github.com/iuer0)) | Desarrollo del videojuego; animaciones de gameplay de los personajes (disparar, recámara vacía, dispararse, esposas, fumar) y su exportación a Unity; **banda sonora** del videojuego; organización y documentación del repositorio |
| **Manel** | Blender y apartado 3D: modelado y preparación de recursos |
| **Bernat** (`Maxber`) | **Desarrollador principal del juego** (junto con Ayman); además, organización, coordinación, seguimiento y capturas |

Detalle de las contribuciones y de los recursos de terceros: [`Docs/AUTORIA.md`](Docs/AUTORIA.md). Si añades o cambias trabajo tuyo, apúntalo ahí.

---

## 8. Contenido sensible y derechos

Este repositorio es **privado** y tiene que seguir siéndolo mientras contenga lo siguiente:

- **Personas reales:** los modelos de los personajes, profesores y un alumno (`Blender/Personaje/`, `Assets/SemestreFinal/Art/Characters/`) usan **fotos reales de sus caras**, y `Blender/Referencias/Fotos reales/` contiene las fotografías originales. Antes de enseñar el juego fuera de clase o publicarlo hay que tener **el permiso de cada persona**.
- **Estampado de la camiseta de Raúl:** lleva la letra de una canción; habría que cambiarlo antes de publicar el juego.
- **Modelos de terceros:** algunos recursos de `LacetaniaBackshotRollet/ModelImports/` y `Modelos/` son de terceros (por ejemplo, el personaje provisional *Hinata*). Revisad sus licencias antes de cualquier distribución, y retirad del juego los que no se puedan usar.

---

## 9. Estado y tareas pendientes

**Estado (noviembre de 2026):** el juego **ya se ha presentado** y está en evaluación. La versión entregada incluye menú principal v10, llegada a la sala de profesores, partida completa con objetos, efectos y estética retro pixelada, build de Windows, modelos de cuatro personajes (tres profesores y un alumno) y animaciones de los personajes por script (disparar, dispararse, esposado, fumar).

A partir de aquí, lo que queda son **mejoras**:

### Errores conocidos

- [ ] **Monster:** al usarla no se muestra la bala que revela.
- [ ] **Lupa:** el personaje no coge el arma.
- [ ] **Esposas:** arreglar la animación.
- [ ] **Teléfono:** animar el objeto.
- [ ] **Mechero:** tras fumarse el cigarro, el mechero se queda en la mano del personaje. Arreglar el bug.
- [ ] **Botón de salir** al acabar una partida: cierra el juego en lugar de volver al menú principal. Arreglarlo.

### Partida y experiencia de juego

- [ ] **Vidas:** que cada jugador vea sus vidas desde su propia perspectiva, en lugar de las dos barras en el mismo sitio.
- [ ] **Final de partida:** cuando acierta la bala que termina la partida, que la pantalla se ponga en negro un momento y después se vea el modelo perdedor muerto.
- [ ] **Tutorial animado** en lugar del tutorial de texto.
- [ ] Valorar un **modo contra la CPU**.
- [ ] Añadir un **objeto nuevo** que, si la siguiente bala es real, haga **2 de daño**.
- [ ] Añadir **pequeñas animaciones o feedbacks** al recibir objetos, para que no pasen desapercibidos.
- [ ] Añadir a los miembros del **equipo de desarrollo como personajes jugables**.
- [ ] Valorar **suavizar las transiciones entre músicas**.
- [ ] Valorar que las **frases que explican los eventos** salgan en la **esquina inferior izquierda**, como si fueran logs.
- [ ] Añadir una opción de **volumen general** (control de volumen global en los ajustes).

### Apartado visual

- [ ] Mejorar el **escenario**.
- [ ] Mejorar el **apartado gráfico** en general.
- [ ] Actualizar la **mesa**.
- [ ] Mejorar la **iluminación de las luces de las vidas**.
- [ ] Valorar **pulir los modelos**.
- [ ] **Retocar el modelo de Raúl.**
- [ ] Título del menú: las letras de cartulina del tablón aún ponen **«SEMESTRE FINAL»**. Para que pongan «RAULETTE» hay que cambiar `title` en `SemestreFinal/Editor/MainMenuSceneBuilder.cs` y regenerar la escena (**Semestre Final ▸ Build Main Menu Scene**), lo que borra los cambios hechos a mano en `MainMenu`.

### Créditos, web y dominio

- [ ] Actualizar los **créditos** del juego (y `Docs/AUTORIA.md`).
- [ ] Retocar la **página web** (material en `Media/Pagina/`).
- [ ] **Ordenar correctamente la página web** (estructura y orden de las secciones).
- [ ] Crear, configurar y publicar un **dominio** para la página.

### Mantenimiento del repositorio

- [ ] `LacetaniaBackshotRollet/Modelos/` y `JuegoUnity/Assets/Juego/Models/` tienen modelos duplicados (~300 MB). Decidir cuál es la fuente y quitar la otra copia.
- [ ] `LacetaniaBackshotRollet/Menu/` es una copia antigua del menú; el bueno es `JuegoUnity/Assets/SemestreFinal/`. Borrarla si nadie la usa.
- [ ] Publicar la build (`JuegoWindows/`) como **GitHub Release** en lugar de guardarla en el repositorio.
- [ ] La carpeta `LacetaniaBackshotRollet/` (nombre antiguo del proyecto) se podría renombrar a `Raulette/`: requiere que todo el equipo vuelva a añadir el proyecto en Unity Hub.

<details>
<summary>Reorganización del 24/11/2026 (qué se movió)</summary>

| Antes | Ahora |
|---|---|
| `AnimacionLupa.blend`, `AnimacionMonster.blend`, `AnimacionPildoras.blend`, `Telefono.blend` (raíz) | `Blender/Objetos/` |
| `Carpeta - IMAGENES REALES A MODELOS/` | `Blender/Referencias/Fotos reales/` |
| Fotos y vídeos sueltos de la raíz | `Media/Pagina/` |
| `Capturas inicio/` | `Media/Capturas/Inicio/` |
| `Assets/SemestreFinal/` + `INSTRUCCIONES.md` (raíz) | `Paquetes/SemestreFinal_v10/` (ya integrado en `JuegoUnity`) |
| `models/profes/Raul_modelo_Blender.zip` | Eliminado: idéntico a `Blender/Personaje/Raul_final.blend` |
| `*.log` de `LacetaniaBackshotRollet/` y `*.blend1` de `Animacions/` | Eliminados (se regeneran solos) y añadidos al `.gitignore` |
| Hojas de pruebas sueltas de `LacetaniaBackshotRollet/` | `LacetaniaBackshotRollet/CapturasQA/` (ahora `Media/Capturas/QA/`) |

El proyecto de Unity **no se ha movido**, para no romper las rutas de Unity Hub de nadie. Todo sigue en el historial de Git.

**Nombre del juego (24/11/2026):** el juego se llama **Raulette** (antes aparecía como *Última Bala* o *Lacetania Backshot Rollet*). Se ha cambiado en la documentación, los comentarios, el nombre del producto en Unity (`productName`) y el ejecutable (`Raulette.exe`). Las carpetas y los identificadores de código (`SemestreFinal`, menús `Lacetania ▸ …`) no se han tocado.

**Retirada del juego (27/11/2026):** se ha eliminado `LacetaniaBackshotRollet/` para volver a subir el juego completo. Antes se movieron fuera las carpetas que no son del juego: `CapturasQA/` → `Media/Capturas/QA/`, `VideoQA/` → `Media/Videos/QA/` y `EmojisDiscord/` → `Media/EmojisDiscord/`.
</details>

---

<sub>Documentación y organización del repositorio: **Marc Canal** ([@iuer0](https://github.com/iuer0)).</sub>
