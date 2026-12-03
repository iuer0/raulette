# PvP en red: cómo jugar y qué falta comprobar

Guía para el equipo. El diseño y el plan están en [`PVP.md`](PVP.md); aquí solo lo práctico.

**Estado:** pasos 1 a 6 hechos y probados de forma automática en Unity 6000.0.84f1 (Linux). **Falta el paso 7: jugar con dos ordenadores de verdad.** Hasta ahora nadie ha visto dibujadas las pantallas nuevas ni ha jugado como cliente, así que es normal que salgan fallos: apuntadlos con la plantilla del final.

## 1. Qué hace falta

- **Los dos ordenadores en la misma red** (el mismo Wi-Fi de clase o de casa). No funciona por Internet sin más: para eso haría falta una VPN tipo Tailscale o ZeroTier, o abrir el puerto en el router.
- **La misma versión del juego en los dos.** Cada acción lleva una suma de control del estado; si las reglas no son idénticas, la partida se corta con «Las dos partidas se han desincronizado».
- **Puerto TCP 7777 libre** en el ordenador que crea la partida.
- **Windows:** la primera vez que se crea una partida, el cortafuegos pregunta si se permite la conexión. Hay que **permitir en redes privadas** (y en públicas si la red del centro sale como pública). Si se cerró sin aceptar, se arregla en *Panel de control ▸ Firewall ▸ Permitir una aplicación*.

## 2. Cómo jugar

### Con dos ordenadores

1. **Quien crea la partida (J1):** menú principal ▸ **EN RED** ▸ **CREAR PARTIDA**. Aparece su IP (por ejemplo `192.168.1.20`) y el puerto 7777, y se queda esperando.
2. **Quien se une (J2):** menú principal ▸ **EN RED** ▸ **UNIRSE**, escribe esa IP y pulsa **CONECTAR** (o Enter). Se puede escribir `ip:puerto` si no es el 7777. El juego recuerda la última IP.
3. **Selección de personajes:** cada uno elige en su panel (J1 a la izquierda, J2 a la derecha). En el otro panel se ve si el rival está eligiendo o ya ha elegido; su personaje queda bloqueado. Si los dos eligen el mismo a la vez, se lo queda J1 y a J2 le sale «… YA ES DE J1. ELIGE OTRO».
4. Tutorial, entrada al aula y a jugar.

Si J1 ve varias IP, la buena suele ser la que empieza igual que la del otro ordenador (por ejemplo, las dos por `192.168.1.`). Si no la encontráis: en Windows `ipconfig` (línea «Dirección IPv4»), en Linux `ip -4 addr`.

### En un solo ordenador (para probar)

Hace falta una compilación y el Editor:

1. En el Editor: *File ▸ Build Profiles*, plataforma del sistema, **Build**.
2. Abrir la compilación ▸ **EN RED** ▸ **CREAR PARTIDA**.
3. En el Editor, **Play** ▸ **EN RED** ▸ **UNIRSE** con `127.0.0.1`.

En red el juego sigue funcionando aunque la ventana no tenga el foco, así que se puede ir cambiando de una ventana a otra.

**Atajo sin menú** (entra directo a la partida con los personajes por defecto): lanzar una instancia con `-raulette-host` y la otra con `-raulette-join 127.0.0.1`. Por ejemplo, en Linux: `./Raulette.x86_64 -raulette-host`.

### Qué cambia respecto a jugar en un solo ordenador

- **Solo actúa quien tiene el turno.** Cuando juega el rival, la cámara se pone en su asiento y solo se mira.
- **No hay pantallas de «entrega el control».** Las de carga y fin de ronda las pasa quien va a jugar; el otro ve «ESPERANDO A QUE EL RIVAL CONTINÚE…».
- **Lupa y teléfono:** la pista solo se ve en el ordenador de quien usa el objeto; el otro ve que el rival está consultando información privada.
- **Revancha:** cualquiera de los dos («Seguir jugando» o R). Si la piden los dos a la vez, no pasa nada.
- **Escape** (sin nada seleccionado) sale al menú y cierra la partida para los dos. **Salir** en la pantalla final cierra el juego.
- **Si el rival se va o se pierde la conexión:** aviso «CONEXIÓN PERDIDA» con el motivo, vuelta al menú a los 4 segundos y la pantalla de red se abre sola con el motivo. Sin datos durante 10 segundos se da la conexión por perdida.

## 3. Si algo falla

| Mensaje o síntoma | Qué mirar |
|---|---|
| «No se pudo conectar…» / «no responde» | IP bien escrita; los dos en la misma red; cortafuegos de Windows en el que crea la partida; que el otro siga en «Esperando al rival». |
| «No se pudo abrir el puerto 7777» | Ya hay otra partida creada en ese ordenador (otra instancia del juego). Cerrarla. |
| «El rival usa otra versión del juego» | Uno de los dos tiene una compilación antigua. Usad la misma. |
| «Al otro lado no hay una partida de Raulette» | La IP es de otro aparato o servicio. |
| «Las dos partidas se han desincronizado» | Versiones con reglas distintas o un fallo del juego. **Apuntadlo siempre** (ver plantilla). |
| Una acción del rival no se ve | Esperad a que termine la animación en curso: las acciones del rival se muestran en orden cuando la pantalla queda libre. Si se queda así, es un fallo. |

## 4. Comprobaciones pendientes (paso 7)

Lo automático ya pasa (apartado 5). Esto solo se puede comprobar a mano. Marcad cada punto e indicad sistema operativo y si era compilación o Editor.

### A. Lo que nadie ha visto todavía (pantallas nuevas)

En batchmode Unity no dibuja la interfaz, así que estas pantallas solo se han probado por dentro.

- [ ] En el menú principal aparece la fila **EN RED** bajo JUGAR, alineada con las demás, y el ratón la resalta.
- [ ] **AJUSTES**, **CRÉDITOS** y **SALIR** siguen funcionando con el ratón (han bajado una fila).
- [ ] Pantalla **PARTIDA EN RED**: textos, botones y «‹ ATRÁS» legibles y sin solaparse, también a 1280×720 y en pantalla completa.
- [ ] **CREAR PARTIDA** muestra la IP correcta del ordenador.
- [ ] **UNIRSE**: se puede escribir la IP con el teclado, el cursor se ve, Enter conecta y Escape vuelve atrás.
- [ ] Los mensajes de error (IP inválida, no conecta) se leen bien.
- [ ] **Selección en red** como J1 y como J2: cada uno elige solo en su panel, el del rival pone «ELIGIENDO…» y luego su personaje, la carta del rival sale bloqueada y el botón pasa a «ESPERANDO…».
- [ ] Empate de personaje (los dos el mismo a la vez): a J2 le sale el aviso y puede elegir otro.

### B. Jugar como cliente (J2)

Hasta ahora solo se ha jugado de verdad desde el lado del host; el cliente era simulado.

- [ ] J2 entra en el aula con su personaje en su asiento y J1 ve el mismo par de personajes.
- [ ] Las cargas de balas son iguales en los dos ordenadores.
- [ ] Cuando juega el rival, la cámara va a su asiento y las animaciones (coger el arma, apuntar, disparar, objetos) se ven bien desde ahí. *Revisión de animaciones: iuer0.*
- [ ] Fuera de turno, los clics no hacen nada.
- [ ] Lupa y teléfono: la pista solo aparece en el ordenador de quien usa el objeto.
- [ ] Esposas, píldoras, bebida y cigarrillo dan el mismo resultado en los dos.
- [ ] Fin de ronda y ronda siguiente: la pantalla la pasa quien empieza la ronda.
- [ ] Partida completa hasta el final, el mismo ganador en los dos, y revancha desde J1 y desde J2.

### C. Casos de borde de verdad

- [ ] Escape en mitad de la partida: el otro ve el aviso y vuelve al menú con el motivo.
- [ ] Cerrar el juego de golpe (Alt+F4) en uno: el otro ve «El rival ha cerrado la partida».
- [ ] Desconectar el Wi-Fi o el cable de uno: el otro avisa en unos 10 segundos.
- [ ] Cambiar de ventana o minimizar durante el turno del rival: al volver, la partida sigue al día.
- [ ] Volver a crear partida justo después de terminar una.

### D. Plataformas

- [ ] **Windows:** el aviso del cortafuegos aparece y, tras aceptarlo, se conecta.
- [ ] **Windows contra Linux** en la misma partida (comprueba que la suma de control coincide en los dos sistemas).
- [ ] **Compilación IL2CPP** (si se usa): contra una compilación Mono o el Editor. Para comparar la suma de control sin jugar: en cada sistema, menú **Lacetania ▸ Validar red (NetSession)**; en la consola tiene que salir `Suma de control de referencia (semilla 7): #80d01136`.

### Límites conocidos (no hace falta apuntarlos)

- A **EN RED** y a los botones de la pantalla de red solo se llega con el ratón.
- Cada ordenador tiene la partida completa: un cliente modificado podría hacer trampa (aceptado, ver `PVP.md`).
- Solo red local; por Internet, VPN.

### Plantilla para apuntar fallos

```
Qué pasó:
Qué esperaba:
Quién (J1 o J2), sistema, compilación o Editor:
Pasos para repetirlo:
Mensaje en pantalla (o captura):
Log: Editor ▸ Console; compilación en Windows %USERPROFILE%\AppData\LocalLow\Lacetania\Raulette\Player.log,
     en Linux ~/.config/unity3d/Lacetania/Raulette/Player.log
```

Las líneas del log que empiezan por `[PvP]` son las importantes (acciones ignoradas o desincronización).

## 5. Pruebas automáticas

Todas en el menú **Lacetania** del Editor, o desde la terminal en `Raulette-Final/JuegoUnity` con el Editor cerrado:

```
Unity -batchmode -projectPath . -executeMethod <método> -logFile -
```

| Menú | Método | Qué prueba |
|---|---|---|
| Validar determinismo de MatchState | `Lacetania.Editor.ValidatePlayableProject.ValidateDeterminism` (añadir `-quit`) | Dos partidas con la misma semilla acaban iguales (paso 1). |
| Validar red (NetSession) | `Lacetania.Editor.ValidateNetSession.Run` (añadir `-quit`) | Conexión, protocolo, personajes, sumas de control, por loopback (pasos 2, 4 y 6). |
| Probar partida en red (Play Mode) | `Lacetania.Editor.NetPlayModeQA.Run` | GameScreen real contra un rival simulado: partidas, revanchas, fuera de turno, desincronización (pasos 3 y 6). |
| Probar selección de personajes en red | `Lacetania.Editor.NetPlayModeQA.RunLobby` | Dos pantallas de selección conectadas (paso 4). |
| Probar menú de partida en red | `Lacetania.Editor.NetPlayModeQA.RunMenu` | Menú real como host y como cliente hasta la partida (pasos 5 y 6). |

Las de Play Mode cierran el Editor solas con código 0 si pasan y 1 si fallan (no llevan `-quit`). Para comprobar que el hotseat sigue igual: `Lacetania.Editor.PacingPlayModeQA.Run` y `Lacetania.Editor.CharacterSelectionQA.Run`. `MenuIntroQA` y `EntrancePresentationQA` ya fallaban en batchmode antes del PvP.
