# PvP en red entre dos ordenadores: contexto y plan

> Documento de traspaso para continuar el desarrollo con Claude Code (o cualquier desarrollador).
>
> **Estado (3 de diciembre de 2026):** pasos 1 a 6 hechos, probados de forma automática en Unity y fusionados en `main` (PR #2). **Falta el paso 7: probar con dos ordenadores reales.** Cómo jugar en red y la lista de comprobaciones pendientes: [`PVP-GUIA.md`](PVP-GUIA.md).

## 1. Objetivo

Que **dos personas jueguen en dos ordenadores distintos**, cada una controlando a su jugador. Hoy el juego es **hotseat**: dos jugadores humanos comparten ordenador y ratón. No hay IA ni código de red.

Decisión tomada con el equipo (Marc): empezar por **LAN / IP directa**. Online con Relay queda para después.

## 2. Qué hay hoy (leído del código en `Raulette-Final/JuegoUnity/Assets/Juego/Scripts/`)

- **`MatchState.cs` (201 líneas)**: estado puro de la partida, sin interfaz. Dos `Contestant` (`health`, `maxHealth`, `roundWins`, `items`), `magazine` (lista de `Shell`), `currentPlayer`, `skipNext[]`, `cuffUsedThisTurn`, `message`, etc.
  Métodos: `StartMatch`, `BeginRound`, `LoadMagazine`, `Shoot(atSelf)`, `PassTurn`, `UseItem(owner, index)`, `StealAndUse(index)`.
  **Toda la aleatoriedad usa `UnityEngine.Random`** (orden y número de balas, objetos repartidos, píldoras, teléfono). Es lo único que impide que dos copias del estado evolucionen igual.
- **`GameScreen.cs` (711 líneas)**: controlador de hotseat. Lee ratón y teclado en `Update`, muta `state` directamente (`state.Shoot`, `state.UseItem`, `state.StealAndUse`, `state.BeginRound`, `state.LoadMagazine`, `state.StartMatch`) y luego lanza corrutinas de presentación (`ItemSequence`, `ShotAftermath`) que **releen `state`** (`state.message`, `state.currentPlayer`, `state.magazine.Count`, etc.). Sin tests.
- **`TableView.cs` (726 líneas)**: la mesa 3D. La cámara y los asientos van por `currentPlayer` (`SetSeat`, `Aim`, `PreviewTarget`, `Fire(shooter, target, ...)`).
- **Selección de personaje**: `CharacterSelection.cs` + `CharacterSession` (estático, en `CharacterRoster.cs`): `PlayerOne` y `PlayerTwo` por defecto `guille` y `raul`; `Choose(roster, first, second)` valida que no se repitan. Se hace en un mismo ordenador, para los dos jugadores a la vez.
- **Menú**: `MenuConnection.cs` (230 líneas) conecta el menú 3D del aula con la selección, los ajustes y los créditos. El menú se genera con scripts de Editor: **los cambios manuales en la escena se pierden al regenerar** (`Lacetania ▸ Generar juego jugable`, y el del menú en `Assets/SemestreFinal/Editor/MainMenuSceneBuilder.cs`).
- **Paquetes de Unity**: el proyecto **no tiene ningún paquete de red** (`Packages/manifest.json`).

## 2.1 Reglas reales (el código manda)

El README de usuario tiene algunas reglas mal. Verificado en `MatchState.cs`:

- Vidas por ronda: 2, 4 y 6. `currentPlayer = (round - 1) % 2` (el jugador que empieza se alterna).
- Carga: con probabilidad del 15 % hay 2 o 4 balas reales y el resto hasta 6 de fogueo. En el resto de casos hay **tantas reales como de fogueo** (de 1 a 4 de cada). **No** es «de 4 a 8 balas con al menos una de cada».
- La carga termina en cuanto no quedan balas **reales**, aunque queden de fogueo (`CheckReload`).
- Objetos: **solo desde la ronda 2**, 2 por jugador y por recarga, máximo 8. **La adrenalina está retirada**: no se reparte y `UseItem` la rechaza.
- Fin de partida: gana quien llega a 2 rondas ganadas, o quien gane la ronda 3.

> Pendiente aparte de PvP: corregir el README (regla de la carga y quitar la adrenalina de la tabla de objetos).

## 3. Diseño elegido: lockstep determinista + réplica de acciones

Es la opción **más barata y con menos riesgo** porque no obliga a reescribir `GameScreen` ni `TableView`:

1. Los dos ordenadores ejecutan **su propia copia de `MatchState`**.
2. El host elige una **semilla** y se la envía al cliente. Los dos crean el estado con un `System.Random(seed)` propio (en vez de `UnityEngine.Random`). Mismos comandos, mismos resultados.
3. Solo se envían **las acciones del jugador** (no el estado). Cada ordenador las aplica con el mismo código que ya existe: el local las ejecuta al pulsar, el remoto al recibirlas.
4. La cámara sigue a `currentPlayer`, como en hotseat. Cuando juega el rival, ves la mesa desde su asiento. No hace falta tocar `TableView` en la primera versión.

### Acciones a replicar (un mensaje por línea de texto)

| Acción | Mensaje | Dónde se genera hoy |
|---|---|---|
| Coger el arma | `AIM` | `Click` (rol `Gun`) |
| Elegir objetivo | `TARGET <owner>` | `SelectTarget` |
| Cambiar de objetivo | `CLEAR` | `ClearTarget` |
| Dejar el arma | `CANCEL` | `CancelSelection` |
| Disparar | `FIRE <0\|1>` (a uno mismo o al rival) | `ConfirmShot` → `Shoot` |
| Usar objeto | `USE <index>` | `UseItem` |
| Robar y usar | `STEAL <index>` | `Steal` (la adrenalina está retirada; puede omitirse) |
| Avanzar la pantalla de carga / ronda | `ADVANCE` | `AdvanceGate` |
| Revancha | `REMATCH` | `NewMatch` |
| Personaje elegido | `CHAR <seat> <id>` | `CharacterSelection` |

Al recibir `FIRE`, `USE`, etc., el remoto **salta las comprobaciones de tiempo** (`confirmAfter`, `interactionUntil`), que ya se cumplieron en el emisor, y llama directamente al método interno.

### Reglas de entrada en modo red

- `localSeat` = 0 en el host y 1 en el cliente. En hotseat vale -1 y todo funciona como hasta ahora.
- Solo se aceptan acciones del ratón si `state.currentPlayer == localSeat`. Cuando no es tu turno, solo miras.
- **Pantallas de «entrega el control»**: en red no tienen sentido (`nextGate = false` salvo fin de ronda o recarga). Las que sí quedan (`ADVANCE`) las pulsa **el jugador cuyo turno viene**, para no duplicarlas si los dos pulsan a la vez.
- **Información privada** (lupa y teléfono): la animación se ve en los dos, pero el **texto de `privateClue` solo se dibuja en el ordenador del jugador que usó el objeto**.

### Transporte

**TCP con `System.Net.Sockets`** (`TcpListener` y `TcpClient`), sin paquetes nuevos. Un hilo lector por conexión y una `ConcurrentQueue<string>` que `Update` vacía en el hilo principal (Unity no permite tocar objetos desde otros hilos). Puerto por defecto 7777. Protocolo: líneas de texto.

Ventajas: nada que instalar, funciona dentro de la misma red. Inconvenientes: no atraviesa routers (para jugar por Internet, VPN tipo Tailscale o ZeroTier, o abrir el puerto). Netcode for GameObjects + Relay queda como mejora futura.

### Protocolo tal como quedó implementado

Cambios respecto a la tabla de arriba, decididos al implementarlo:

- Inicio: el host envía `SEED <n>` en cuanto se conecta el rival (antes de la selección). Antes, cada lado manda `HELLO RAULETTE <versión>`; si no coincide, se corta.
- `CHAR <asiento> <id>`: si los dos eligen el mismo a la vez, se lo queda el host y el cliente vuelve a elegir. Los dos lados aplican la misma regla.
- `FIRE 1` es dispararse a uno mismo; `FIRE 0`, al rival. `STEAL` no existe (adrenalina retirada).
- Las acciones que cambian la partida (`FIRE`, `USE`, `ADVANCE`, `REMATCH`) llevan al final la suma de control del estado resultante: `FIRE 1 #80d01136` (`MatchState.Checksum`, FNV-1a de 32 bits sobre `Fingerprint()`). Si no coincide, se envía `DESYNC` y se corta.
- `PING` cada 2 s desde un hilo propio; 10 s sin datos = conexión perdida.
- Las acciones del rival se aplican en orden cuando la presentación local está libre (no se saltan animaciones).
- Revancha desde cualquiera de los dos; si llegan dos a la vez, la segunda se descarta en los dos lados.

Clases: `NetSession` (TCP), `NetLink` (semilla, asiento, personajes, cola de acciones; `NetLink.Current` sobrevive al cambio de escena), `NetLobbyMenu` (pantalla de red), y los cambios en `GameScreen`, `CharacterSelection`, `MenuConnection` y `MenuArt`.

### Límite conocido (aceptado)

Cada ordenador tiene la partida completa, incluido el orden del cargador. Un cliente modificado podría hacer trampa. Para un proyecto de clase es aceptable; si se quisiera evitar, el host tendría que ser el único con `MatchState` y enviar solo lo que cada jugador debe ver. Eso sí exige reescribir la presentación.

## 4. Plan de trabajo (en este orden)

1. **`MatchState` determinista**: recibir un `System.Random` (con constructor de semilla) en lugar de `UnityEngine.Random`. Modo local: semilla aleatoria, sin cambios de comportamiento. *(Probar: dos `MatchState` con la misma semilla y la misma secuencia de acciones acaban idénticos.)*
2. **`NetSession`** (clase nueva): hospedar, conectar por IP, enviar y recibir líneas, estado de la conexión, desconexión. Sin dependencias de Unity salvo el hilo principal.
3. **`GameScreen`**: `localSeat`, restricción de entrada, emisión de acciones y recepción. Cambiar `Shoot`, `UseItem`, `ConfirmShot`, `SelectTarget`, `ClearTarget`, `CancelSelection`, `AdvanceGate`, `NewMatch`.
4. **Selección de personajes y semilla**: cada jugador elige el suyo (`CHAR`); el host envía `SEED <n>` al empezar.
5. **Menú «PARTIDA EN RED»**: pantalla con **Crear partida** (muestra tu IP) y **Unirse** (campo de IP). Es lo más delicado por cómo se genera la escena: lo más simple es una capa `OnGUI` encima del menú, sin tocar la escena.
6. **Casos de borde**: desconexión del rival (volver al menú con mensaje), revancha, cerrar la partida, que el rival pulse Escape.
7. **Probar con dos instancias**: una compilación y el Editor, o **Multiplayer Play Mode** (Unity 6).

**Hecho:** 1 (`a0cbd79`), 2 (`4a0a7a4`), 3 (`3e67ece`), 4 (`e7de045`), 5 (`6a41f41`), 6 (`5dfaf4f`). **Pendiente:** 7, con la lista de [`PVP-GUIA.md`](PVP-GUIA.md#4-comprobaciones-pendientes-paso-7).

## 5. Qué falta por leer antes de tocar

No se han leído todavía: `TableView.cs`, `CharacterSelection.cs`, `MenuController.cs`, `MenuOption.cs` y `MatchFinale.cs`. Mirar sobre todo: dónde se fija `CharacterSession`, cómo se entra a `Juego.unity` desde el menú (`PlayLauncher`) y si `TableView.SetSeat` supone que el ratón es siempre del jugador activo.

**Respuestas (ya leídos):** `CharacterSession` solo se fija en `CharacterSelection.Confirm` y los personajes se colocan en `TableView.Awake` (`CharacterSeatSetup`), por eso en red se eligen antes de cargar `Juego`. `PlayLauncher` no existe: se entra con `SceneManager.LoadScene("Juego")` en `MenuConnection`. `TableView.SetSeat` solo mueve cámara y figuras; la entrada está toda en `GameScreen`.

## 6. Restricciones del entorno de quien lo ha preparado

- ~~No hay Unity ni compilador de C# en el entorno donde se escribió este plan. Nada de esto se ha compilado ni probado.~~ Ya compilado y probado en Unity 6000.0.84f1 (Linux); las pruebas automáticas están en [`PVP-GUIA.md`](PVP-GUIA.md#5-pruebas-automáticas).
- Hacer `git pull --rebase` antes de empujar. El PvP ya está en `main`; para cambios grandes, una rama y un pull request.
- El repositorio es público: no subir nada con datos personales.
- Convención de commits: mensaje en castellano, línea corta de resumen y cuerpo con el porqué.

## 7. Reparto sugerido

| Parte | Quién |
|---|---|
| `MatchState` determinista y pruebas | Ayman / Bernat |
| `NetSession` y `GameScreen` | Ayman / Bernat |
| Menú de red y selección de personajes | Ayman / Bernat con Isaac (si toca la escena del menú) |
| Revisión de animaciones al ver al rival desde su asiento | iuer0 |

## 8. Prompt para empezar en Claude Code

> Lee `Docs/PVP.md`, cambia a la rama `pvp` y empieza por el paso 1 (`MatchState` determinista). Antes de escribir, lee los ficheros del apartado 5. Compila en Unity y dime qué has probado y qué no.
