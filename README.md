# Raulette

> Un juego de supervivencia por turnos, inspirado en *Buckshot Roulette*, que transcurre de noche en la sala de profesores del **Institut Lacetània**.

![Menú principal de Raulette](Media/Capturas/Final/01-menu-principal.png)

**Raulette** es un juego para **dos jugadores en el mismo ordenador**. Os sentáis frente a frente, con una pistola cargada con balas reales y de fogueo mezcladas, y por turnos decidís a quién apuntar. Los **objetos** que recibís en cada recarga pueden cambiar la partida. Gana quien sobreviva a dos rondas.

Es el proyecto del módulo de **Proyecto Intermodular** de 2.º de CFGM SMX (curso 2026‑2027). El nombre juega con *roulette* y con **Raúl**, uno de los profesores que puedes elegir como personaje.

| | |
|---|---|
| **Versión** | 1.0.0 |
| **Plataforma** | Windows de 64 bits |
| **Jugadores** | 2, por turnos, en el mismo ordenador |
| **Control** | Ratón y teclado |
| **Idioma** | Catalán y castellano a la vez (no hay selector de idioma) |
| **Tamaño** | Unos 250 MB |

---

## Índice

1. [Descargar y ejecutar](#1-descargar-y-ejecutar)
2. [Cómo se juega](#2-cómo-se-juega)
3. [Objetos](#3-objetos)
4. [Controles](#4-controles)
5. [Ajustes de vídeo y sonido](#5-ajustes-de-vídeo-y-sonido)
6. [Problemas frecuentes](#6-problemas-frecuentes)
7. [Créditos](#7-créditos)
8. [Para desarrolladores](#8-para-desarrolladores)

---

## 1. Descargar y ejecutar

Necesitas un PC con **Windows de 64 bits** y [Git](https://git-scm.com/downloads) instalado. El repositorio completo pesa más de 1 GB (incluye el proyecto de Unity y los archivos de trabajo), así que lo más cómodo es **bajar solo la carpeta del juego**.

### Opción A: solo el juego (recomendada)

Abre una terminal (por ejemplo **Git Bash**) en la carpeta donde quieras guardarlo y ejecuta:

```bash
git config --global core.longpaths true
git clone --filter=blob:none --no-checkout https://github.com/iuer0/raulette
cd raulette
git sparse-checkout set --cone Raulette-Final/JuegoWindows
git checkout main
```

El juego queda en **`raulette/Raulette-Final/JuegoWindows/`**.

> **MSYS2:** allí `~` no es tu carpeta de Windows, sino `C:\msys64\home\<usuario>`. Escribe `explorer .` en la terminal para abrir la carpeta, o clona antes en una ruta de Windows (por ejemplo `cd /c/Juegos`).

### Opción B: todo el repositorio

```bash
git clone https://github.com/iuer0/raulette
```

También puedes usar **Code ▸ Download ZIP** en la página de GitHub y extraerlo, pero es la descarga más pesada.

### Ejecutar

Abre **`Raulette.exe`** con doble clic.

- **No copies ni muevas solo el `.exe`.** Tiene que estar junto a las carpetas `Raulette_Data/` y `MonoBleedingEdge/` y al archivo `UnityPlayer.dll`.
- Si **Windows SmartScreen** avisa de una «aplicación no reconocida», pulsa **Más información ▸ Ejecutar de todas formas**. La build no está firmada digitalmente.
- Al arrancar hay una introducción. Mantén **Espacio** para saltarla.

---

## 2. Cómo se juega

### Antes de empezar

1. En el menú principal pulsa **JUGAR** (el tutorial del juego explica las reglas antes de la primera partida).
2. **Cada jugador elige un personaje** de los cuatro disponibles: **Guille**, **Raúl**, **Joan Ramon** y **Albert**. No se puede repetir personaje.

![Selección de personajes](Media/Capturas/Final/02-seleccion-personajes.png)

3. Una breve llegada en primera persona te lleva a la sala de profesores. Os sentáis frente a frente y empieza la partida.

![Mesa al inicio de la partida](Media/Capturas/Final/03-mesa-inicio-partida.png)

### Reglas

- La partida tiene **hasta tres rondas**, con **2, 4 y 6 vidas** respectivamente. **Gana quien gane dos rondas.**
- En cada carga la pistola recibe **entre 4 y 8 balas**, con **al menos una real y una de fogueo**. El juego anuncia cuántas hay de cada tipo, pero no en qué orden salen.
- En tu turno apuntas **al rival** o **a ti mismo** y disparas:
  - **Bala real:** quien recibe el disparo pierde una vida.
  - **Bala de fogueo:** no hace daño.
  - Si te disparas **a ti mismo** y es de **fogueo**, **conservas el turno**. En cualquier otro caso, el turno pasa al rival.
- Cuando se vacía la pistola se **recarga**. Cada jugador recibe entonces **hasta dos objetos nuevos** (máximo **ocho** en la mesa).
- Si te quedas sin vidas, pierdes la ronda.

![Apuntando al rival](Media/Capturas/Final/04-apuntando-al-rival.png)

---

## 3. Objetos

Los objetos se usan en tu turno, antes de disparar, con un clic.

| Objeto | Efecto |
|---|---|
| **Adrenalina** | Roba un objeto del rival y lo usa al momento |
| **Bebida** | Expulsa la bala actual y te dice cuál era |
| **Esposas** | El rival pierde su próximo turno |
| **Lupa** | Te revela la bala actual |
| **Píldoras** | 50 %: recuperas hasta dos vidas · 50 %: pierdes una |
| **Teléfono** | Revela una bala futura al azar |
| **Porro / cigarro** | Recuperas una vida |

---

## 4. Controles

| Acción | Cómo |
|---|---|
| Elegir personaje, objeto u objetivo | **Clic** con el ratón |
| Disparar | Clic en el **arma** de la mesa y luego en el **rival** o en la **cruz de tu lado** (para dispararte). Un segundo clic sobre el objetivo dispara |
| Usar un objeto | Clic sobre él |
| Cambiar de objetivo | El texto de la parte inferior de la pantalla |
| Pasar el turno | **Espacio** |
| Cancelar la selección o volver al menú | **Escape** |
| Revancha | **R** |
| Saltar la introducción del arranque | Mantener **Espacio** |

---

## 5. Ajustes de vídeo y sonido

Se encuentran en el **menú principal**.

- **Vídeo:** resolución, frecuencia de refresco (Hz) compatible en pantalla completa, límite de FPS y V‑Sync.
- Con **V‑Sync** activado, los FPS se sincronizan con el monitor. El límite de FPS que hayas puesto se conserva para cuando lo desactives.
- **Sonido:** también tiene sus ajustes en el menú principal.

---

## 6. Problemas frecuentes

| Problema | Qué hacer |
|---|---|
| **No abre** o se cierra al instante | Comprueba que has descargado toda la carpeta `JuegoWindows` y que `Raulette.exe` está junto a `Raulette_Data/`, `MonoBleedingEdge/` y `UnityPlayer.dll`. Si lo has movido, vuelve a la carpeta original |
| **Windows SmartScreen** bloquea el archivo | **Más información ▸ Ejecutar de todas formas** |
| El antivirus lo marca | Es un falso positivo habitual en juegos hechos con Unity y sin firmar. Añade la carpeta a las excepciones si confías en la descarga |
| El **clon falla** con rutas largas | Ejecuta `git config --global core.longpaths true` y vuelve a intentarlo |
| No encuentro la carpeta descargada (**MSYS2**) | Escribe `explorer .` en la terminal, o consulta la nota de la [sección 1](#1-descargar-y-ejecutar) |
| La imagen va **lenta** o a tirones | Baja la resolución o activa el límite de FPS en los ajustes de vídeo |
| Quiero **salir** de la partida | **Escape** vuelve al menú. Con **Alt + F4** se cierra el juego |

Si encuentras un fallo, avisa al equipo explicando qué ocurrió y, si puedes, con una captura.

---

## 7. Créditos

| Persona | Aportación |
|---|---|
| **Isaac** (*MasterMind*) | Dirección artística, menú principal, escena de llegada, **modelos de los cuatro personajes** e integración |
| **Ayman** | Desarrollador principal del juego |
| **Bernat** (`Maxber`) | Desarrollador principal del juego; organización, coordinación y capturas |
| **Marc Canal** ([`iuer0`](https://github.com/iuer0)) | Desarrollo, **animaciones de los personajes**, **banda sonora** y organización del repositorio |
| **Manel** | Modelado 3D |
| **César** | Documentación del desarrollo en una página web |

Los recursos de terceros y el detalle de cada contribución están en [`Docs/AUTORIA.md`](Docs/AUTORIA.md).

---

## 8. Para desarrolladores

El código fuente está en `Raulette-Final/JuegoUnity/` (Unity **6000.0.84f1**). La estructura del repositorio, los flujos de trabajo con Unity, Blender y Mixamo, las normas de Git y las tareas pendientes están en el **[manual de desarrollo](Docs/DESARROLLO.md)**.

---

<sub>Documentación y organización del repositorio: **Marc Canal** ([@iuer0](https://github.com/iuer0)).</sub>
