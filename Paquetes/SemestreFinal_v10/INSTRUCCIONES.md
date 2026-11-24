# Semestre Final v10 (menú + partida unidos)

> **Nota (reorganización del 24/11/2026):** este es el paquete del menú tal como se entregó. **Ya está integrado** en el juego, en `LacetaniaBackshotRollet/JuegoUnity/Assets/SemestreFinal/`: para jugar o desarrollar, usad ese proyecto (ver el [README principal](../../README.md)). Esta copia se conserva como referencia y para montarlo en un proyecto nuevo.

Para el equipo y para cualquier asistente de IA que trabaje con estos archivos. Léelo antes de tocar nada.

*Menú, escena de inicio, Raúl y dirección artística: **Designed and directed by Isaac | MasterMind**. Autoría completa en [`Docs/AUTORIA.md`](../../Docs/AUTORIA.md).*

## Novedades de la v10

- **Menú y partida unidos:** JUGAR → fundido a negro → aula de profesores (escena de llegada) → cámara de juego.
- **Play en el editor empieza siempre en el menú** (se puede desactivar, ver abajo).
- **Cámara de juego sentado** (`SeatedLook`): mirar alrededor con ratón o stick derecho, con límites.
- Raúl: aplaude **de espaldas** (30° a la derecha) con **palmadas grabadas**, gira a los **5 s** y al sentarse el jugador se queda **quieto y serio** (sin inclinarse).

## Qué hay en el repositorio

> Rutas relativas a la **raíz del repositorio**. `Assets/` está ahora en `Paquetes/SemestreFinal_v10/Assets/`.

| Carpeta / archivo | Qué es |
|---|---|
| `Paquetes/SemestreFinal_v10/Assets/SemestreFinal/` + `.meta` | Todo el código y los assets de Unity: menú, aula de profesores, Raúl animado, sonidos. Va dentro de `Assets/` del proyecto |
| `Docs/escenario-aula-profesores.md` | Diseño del aula de profesores (planta, luces, cámaras, llegada, Raúl, cámara de juego) |
| `Docs/AUTORIA.md` | Registro central de autoría y contribuciones del equipo |
| `Blender/Personaje/Raul_final.blend` | Modelo final de Raúl (Blender 5.2) con rig Rigify y todas las texturas empaquetadas |
| `Blender/Personaje/Raul_para_Mixamo_v2.fbx` | Malla sola de Raúl (1,80 m, texturas incrustadas) para subir a Mixamo |
| `Blender/Vista_Jugador/` | Modelo del aula (OBJ) y `Vista_Jugador_Raul.blend`: el aula con la cámara exacta del jugador sentado, para animar a Raúl. Ver su `LEEME.md` |

## Montarlo en Unity (una vez)

1. Proyecto **Universal 3D** con **Unity 6000.0.84f1** (la versión del equipo).
2. Copiar `Assets/SemestreFinal/` **y** `Assets/SemestreFinal.meta` de esta carpeta (`Paquetes/SemestreFinal_v10/`) dentro de `Assets/` del proyecto. Los `.meta` son obligatorios: guardan las referencias entre archivos.
3. En Unity:
   - **Window ▸ TextMeshPro ▸ Import TMP Essential Resources**.
   - **Semestre Final ▸ Apply Render Settings** (Render Scale 0,6 + escalado pixelado: es el aspecto retro).
   - **Semestre Final ▸ Configure SSAO + Decal (PC_Renderer)**.
   - **Semestre Final ▸ Unir menú y partida** (pone `MainMenu` y `AulaProfesores` en Build Settings, en ese orden, y el lanzador de JUGAR en el menú).
4. Pulsar **Play**: empieza en el menú aunque tengas abierta otra escena.
   - Para probar solo el aula: desmarcar **Semestre Final ▸ Play empieza en el menú**, abrir `AulaProfesores` y Play.
   - La llegada se salta con Espacio/Enter/Escape.

Si aparece algo rosa: el proyecto no usa URP. Si los textos no salen: falta el paso de TMP.

## Regla importante: las escenas se generan por código

`MainMenu.unity` y `AulaProfesores.unity` las construyen los scripts de `SemestreFinal/Editor/`:

- `MainMenuSceneBuilder.cs` → menú **Semestre Final ▸ Build Main Menu Scene**
- `AulaProfesoresBuilder.cs` → menú **Semestre Final ▸ Build Aula Profesores (propuesta)**

**Si se edita una escena a mano y luego se usa uno de esos "Build", los cambios manuales se pierden.** Dos formas de trabajar, elegid una:

- **Cambios en el código** (recomendado): modificar posiciones, tamaños y luces en el builder y volver a generar. Todo queda documentado y reproducible.
- **Cambios a mano**: editar la escena en Unity y **no volver a usar** su "Build". A partir de ahí, la escena es la fuente de verdad.

## Mapa del código

| Archivo | Para qué |
|---|---|
| `Runtime/Menu/MenuController.cs` | Navegación del menú (teclado, mando, ratón). Opciones: JUGAR, AJUSTES, CRÉDITOS, SALIR. Evento `OptionConfirmed` para enganchar el juego |
| `Runtime/Menu/PlayLauncher.cs` | JUGAR: espera a que la cámara mire al aula y carga la partida (`gameScene`, `delay`) |
| `Runtime/Gameplay/SceneTransition.cs` | Cambio de escena con fundido a negro (y de sonido). `SceneTransition.Load("Escena")` desde cualquier sitio |
| `Runtime/Menu/MenuOption.cs` | Cada folio del tablón (capas, animación de selección) |
| `Runtime/Menu/MenuCameraRig.cs` | Cámara en mano (`handheld`: 0 = fija, opción de accesibilidad) |
| `Runtime/Interaction/AroHorario.cs` | El glifo de interacción (12 marcas sin el "11", aguja a las 11:29) |
| `Runtime/Lighting/FluorescentFlicker.cs` | Parpadeo de fluorescentes con su tubo sincronizado |
| `Runtime/Lighting/LightDust.cs` | Polvo en la luz que se apaga con su fluorescente |
| `Runtime/Gameplay/SeatIntro.cs` | Escena de llegada del aula. Eventos `StepStarted` (cada tramo) y `onFinished` (empezar la partida) |
| `Runtime/Gameplay/SeatedLook.cs` | Cámara de juego sentado: mirar con límites (55° lados, 35° abajo, 15° arriba), vuelve sola al frente |
| `Runtime/Gameplay/ChairSpin.cs` | La silla del profesor: empieza de espaldas (`startAngle`) y gira a los `spinAtSeconds` (o en el paso `spinAtStep`) |
| `Runtime/Gameplay/TeacherSequence.cs` | Animaciones de Raúl: aplauso → quieto mirando (al girar). `leanOnSeated` = inclinarse al sentarse (desactivado) |
| `Runtime/Gameplay/AnimatorLookAt.cs` | La cabeza del Raúl animado sigue al jugador (IK del Animator) |
| `Runtime/Audio/ClapSound.cs` | Palmadas: evento de animación `Palmada` → un clip al azar de `Art/Audio/Aplauso/` (solo mientras aplaude de verdad) |
| `Runtime/Gameplay/HeadTracker.cs` | La cabeza del Raúl fijo (sin Mixamo) sigue al jugador |
| `Editor/GameFlowSetup.cs` | **Unir menú y partida** y **Play empieza en el menú** |
| `Editor/RaulMixamoSetup.cs` | Configura los FBX de Mixamo (Humanoid, bucles, eventos de palmada) y crea `AC_Raul.controller` |
| `Editor/AulaProfesoresBuilder.cs` | Genera el aula de profesores (escena `AulaProfesores`) |
| `Editor/InstitutoExport.cs` | `.unitypackage` y OBJ del aula; `ExportPlayerView`: aula + cámara del jugador para Blender |
| `Runtime/Core/InstitutoClock.cs` | Hora congelada 11:29 y "pulso del timbre" común |
| `Editor/InstitutoPalette.cs` | Todos los materiales (colores de la paleta, siempre desaturados) |
| `Editor/InstitutoTextures.cs` | Texturas procedurales en gris (baldosa, terrazo, madera, gotelé…) |
| `Editor/InstitutoAmbience.cs` | Desgaste (decals) y polvo |
| `Editor/InstitutoBatch.cs` / `InstitutoVideo.cs` | Herramientas de línea de comandos (capturas y vídeo con sonido de palmadas) |

## Reglas de dirección artística (no romperlas)

- **Toda luz tiene una fuente visible** (un tubo, una pantalla, una farola). Nada de luces de colores sin objeto que las produzca.
- **El rojo solo existe en LEDs** pequeños.
- **Nada de sangre**, grafitis, destrozos ni gore.
- **Colores desaturados**; tres acentos: verde (salida), naranja (sillas), azul (papeleras/taquillas).
- **La hora congelada es 11:29**; los relojes no tienen el "11".
- Low-poly honesto, texturas pequeñas, Render Scale 0,6 con filtro Nearest-Neighbor.

## El profesor (Raúl) en el aula: "la silla que gira"

Raúl está **animado con Mixamo** (`Art/Characters/Raul/Mixamo/`: `Raul_Aplauso`, `Raul_Reposo`, `Raul_Apoyarse`):

1. Al entrar, Raúl está **de espaldas, girado 30° a la derecha**, **aplaudiendo despacio** (palmadas grabadas en `Art/Audio/Aplauso/`).
2. A los **5 s**, deja de aplaudir, **la silla gira hasta quedar de cara** (arranque lento, se pasa un poco y frena) y su cabeza sigue al jugador.
3. El jugador se sienta y Raúl se queda **quieto y serio**, mirándole.

Ajustes en `AulaProfesoresBuilder.cs` (`PlaceAnimatedTeacher`): `TeacherBackAngle` = −150 (180 = totalmente de espaldas) y `spinAtSeconds` = 5.
Si faltan los FBX de Mixamo, el aula usa el modelo fijo `Raul_Sentado.fbx` (sin aplauso).

**Es la cara de una persona real** y la camiseta lleva un estampado con la letra de una canción: para publicar el juego, pedid permiso a la persona y cambiad el estampado por un diseño propio. El audio del aplauso viene de un vídeo: comprobad que se puede usar o sustituidlo.

## Autoría

- **Isaac | MasterMind**: dirección artística e identidad visual, menú principal, escena de inicio, los cuatro personajes (fotografías, Blender, Mixamo) e integración con el juego. Detalle y pruebas en [`Docs/AUTORIA.md`](../../Docs/AUTORIA.md).
- Las atribuciones también están en los propios recursos: cabecera de los scripts de `SemestreFinal`, metadatos de Unity (**Semestre Final ▸ Autoría ▸ Mostrar**) y `Blender/Personaje/AUTORIA.md`.
- Dentro del juego hay unos pocos detalles de autor escondidos, como la lista de clase de CRÉDITOS. Son decorativos: no afectan a nada y cualquiera puede cambiarlos en los builders.

## Pendiente

- Importar las animaciones de los personajes con la pistola (las está haciendo un compañero en Blender con `Blender/Vista_Jugador/Vista_Jugador_Raul.blend`).
- La coleta de Raúl.
