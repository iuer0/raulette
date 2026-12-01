# Autoría y contribuciones: Raulette (menú «Semestre Final»)

Registro central de quién ha hecho qué en el proyecto. Las atribuciones también están **en los propios recursos**: en la cabecera de los scripts de `SemestreFinal`, en los metadatos de Unity (`userData` de los `.meta`, menú **Semestre Final ▸ Autoría**) y dentro del juego. No dependen solo de esta página.

---

## ISAAC | MasterMind

**Isaac** es el nombre real; **MasterMind** es su firma personal.

> **Responsable principal de la identidad visual, la presentación y la personalidad del juego.**
> Isaac ha convertido una base jugable en un juego con aspecto, atmósfera y voz propios: lo primero que ve el jugador, del menú hasta la cara del rival, pasa por sus decisiones.

### Lo que ha aportado

**1. Dirección artística e identidad visual**
- Define el mundo del juego: **un instituto de noche, congelado a las 11:29**, con luz que siempre sale de algo visible (tubos fluorescentes, pantallas, farolas), paleta desaturada y aspecto **retro pixelado** (render al 60 % con escalado *nearest-neighbor*).
- Fija las reglas que mantienen la coherencia del conjunto: nada de sangre ni gore, el rojo solo en LEDs, tres colores de acento y relojes sin el "11".
- Decide y ajusta en cada versión el polvo en la luz (más discreto a petición suya), el oscurecimiento de los bordes en el menú, el color de los ajustes y el detalle de suelo, sillas, mesas y techo.

**2. Menú principal** (`Assets/SemestreFinal/Scenes/MainMenu.unity`)
- Concepto y dirección del **menú diegético**: las opciones son folios clavados en un tablón de corcho de un pasillo del instituto. Incluye el "Aro Horario" (un reloj de 12 marcas sin el 11, aguja a las 11:29).
- Lo ha iterado hasta la versión v10:
  - corregir el pilar que tapaba la pizarra de ajustes;
  - dar color a los ajustes;
  - añadir detalle al suelo, las mesas y el techo;
  - quitar "Partida privada" porque el juego es contra un rival;
  - unir el menú con la partida.
- Su menú es **el que usa el juego del equipo**. El README de `JuegoUnity` lo llama *"el menú suministrado"*, y el commit `25374f0` es suyo.

**3. Escena de inicio** (`Assets/SemestreFinal/Scenes/AulaProfesores.unity`)
- Idea y dirección de la llegada en primera persona: el jugador entra en la sala de profesores de noche. El profesor, de espaldas, **aplaude despacio**; su silla **gira** cuando el jugador se acerca, le mira y espera a que se siente.
- Ha dirigido el ritmo plano a plano:
  - aplauso antes del giro, caminar más lento, aplauso más largo;
  - el giro a los 5 s, de espaldas y solo 30° a la derecha;
  - quitar la animación final porque *"parece un flan"*: Raúl se queda serio.
- **El aula es fiel a la real gracias a él:** tomó las fotografías de la sala de profesores y marcó a mano las correcciones (posición de las puertas, ordenadores que faltaban). La puerta lateral, el rack, el archivador, la encimera del café, las taquillas y la mesa redonda están donde están en el instituto.

**4. Los personajes: Raúl, Guille, JoanRa y Albert**
- Isaac ha hecho **los modelos de los cuatro personajes** del juego (tres profesores y un alumno): cabeza, textura de la cara, ropa y preparación en Blender y Mixamo, a partir de sus fotografías de referencia. Detalle por personaje en [`Blender/Personaje/AUTORIA.md`](../Blender/Personaje/AUTORIA.md).
- **Raúl:** fotografías originales tomadas por Isaac (cara y ropa) y su **edición y preparación en Blender**: textura de la cara, ropa, camiseta, versiones sin becas ni zapatos para Mixamo, y pruebas de cabeza entre el 15 y el 20 de octubre (`AManoModeloCabezaRaul`, `RaulCabezasincoletal`, `Raul_nobecas_sinzapatos`…).
- Todos hechos sobre la malla base CC0 *"Lowpoly Human Rigged"* (Blend Swap #91580). Los personajes (cara, ropa, aspecto y preparación) son suyos.
- **Su modelo es la base de todas las animaciones de los personajes del equipo**: las animaciones de disparo de iuer0 (`Animacions/Raul_disparar*.blend`) parten de `Raul_final.blend`.

**5. Animaciones de Mixamo para la escena de inicio**
- Subió el modelo a Mixamo, buscó y eligió las animaciones (aplauso sentado, reposo sentado, apoyarse) y las descargó para integrarlas en la llegada.

**6. Sonido del aplauso**
- Eligió el audio del aplauso lento y decidió cómo debía sonar. Se recortó en palmadas sueltas sincronizadas con las manos de Raúl (`Art/Audio/Aplauso/`).

**7. Integración y coordinación técnica**
- Unió su menú y su escena de inicio con el juego del equipo (`Raulette-Final/JuegoUnity`): JUGAR → llegada al aula → partida. Comprobó que la validación del equipo seguía pasando y gestionó las uniones en Git sin pisar el trabajo de nadie (commits `079b608`, `9ad6132`).
- Preparó para el animador del equipo la **vista exacta del jugador en Blender** (`Blender/Vista_Jugador/`), para que las animaciones se vean bien desde la cámara del juego.
- Mantiene la documentación del proyecto (`Paquetes/SemestreFinal_v10/INSTRUCCIONES.md`, `Docs/`).

### Cómo se ha hecho

Isaac ha llevado la **idea, la dirección y todas las decisiones** (qué se ve, cómo se mueve, cuándo pasa cada cosa y qué no le convence) y ha aportado el **contenido original**: fotografías del aula y del profesor, trabajo en Blender, animaciones de Mixamo y sonidos. El código de `SemestreFinal` se ha implementado con **asistencia de IA (Claude)** a partir de sus indicaciones y correcciones, versión a versión.

### Archivos con su firma

| Recurso | Atribución |
|---|---|
| Scripts de `Assets/SemestreFinal/` (`.cs`, `.shader`) | Cabecera: *Diseñado y dirigido por Isaac \| MasterMind* |
| `Scenes/MainMenu.unity` | *Designed and directed by Isaac \| MasterMind · Visual direction: Isaac* (metadatos) |
| `Scenes/AulaProfesores.unity` | *Designed and directed by Isaac \| MasterMind* (metadatos) |
| `Art/Characters/Raul/T_Raul_Cara.jpg`, `T_Raul_Camiseta.png` | *Original asset by MasterMind* (metadatos) |
| `Art/Characters/Raul/Raul_Sentado.fbx` y `Mixamo/*.fbx` | Modelo de Isaac \| MasterMind; animaciones de Mixamo elegidas e integradas por él (metadatos) |
| `Art/Audio/Aplauso/Palmada_*.wav` | Elegido, recortado e integrado por Isaac \| MasterMind (metadatos) |
| `Blender/Personaje/` | `AUTORIA.md` de la carpeta |

### Detalles escondidos en el juego

Son detalles de autor discretos que no cambian nada de la partida:

- **Menú → CRÉDITOS:** la "Lista de clase · 2º B" con el equipo, encabezada por *Isaac | MasterMind*.
- **Menú → AJUSTES:** algo escrito a lápiz en una esquina de la pizarra…
- **Menú:** el post-it de la versión va firmado.
- **Aula de profesores:** entre las 35 taquillas con la etiqueta en blanco, una tiene dueño.
- **Aula de profesores:** un ordenador junto a la mesa de juego lleva una pegatina de inventario poco habitual.

---

## El resto del equipo

Roles resumidos por el equipo (orientativos):

| Persona | Contribución |
|---|---|
| **[Ayman](https://github.com/mainnesk)** | **Desarrollador principal del juego** junto con Bernat: base, estructura y funcionalidades de la partida; adaptación de la base para convertirla en nuestro proyecto |
| **[César](https://github.com/SrCente)** | **Documentación del desarrollo** del videojuego en una página web |
| **[iuer0](https://github.com/iuer0)** | Desarrollo del videojuego; creación e integración de las animaciones de gameplay de los personajes (disparar, recámara vacía, dispararse, esposas, fumar…); **banda sonora** del videojuego; organización y documentación del repositorio |
| **[Manel](https://github.com/jhoanmanelcastillo25-afk)** | Tareas de Blender y apartado 3D; modelado y preparación de recursos |
| **[Bernat](https://github.com/bernatcasasg-hue)** | **Desarrollador principal del juego** junto con Ayman; además, organización del equipo, coordinación y seguimiento, y capturas del proyecto |

**Decisiones colectivas o a petición del equipo** (no atribuidas a una sola persona):
- el plano principal de la mesa (plano D), la altura de la mesa de juego y su posición junto a la ventana;
- la cámara en mano, el desgaste y el polvo del menú (mejoras pedidas por el equipo);
- el nivel de saturación del color y la viñeta.

## Recursos de terceros

- **Malla base de Raúl:** "Lowpoly Human Rigged", Blend Swap #91580, licencia CC0 (dominio público; el autor agradece la mención).
- **Animaciones de la llegada:** Mixamo (Adobe).
- **Audio del aplauso:** de origen externo; comprobad que se puede usar antes de publicar.
- **Cara y camiseta de Raúl:** son de una persona real, y el estampado lleva la letra de una canción. Para publicar el juego, pedid permiso y cambiad el estampado.

## Mantener este registro

Si alguien añade o cambia trabajo suyo, que lo apunte aquí. Para añadir la autoría a los metadatos de un recurso nuevo, se añade una línea en `Assets/SemestreFinal/Editor/Autoria.cs` y se usa **Semestre Final ▸ Autoría ▸ Escribir metadatos**.
