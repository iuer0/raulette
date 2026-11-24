# Última Bala

Proyecto local para **Unity 6 6000.0.84f1**. Dos personas juegan por turnos en el mismo ordenador. La escena inicial es `Assets/SemestreFinal/Scenes/MainMenu.unity`; después viene la llegada al aula (`Assets/SemestreFinal/Scenes/AulaProfesores.unity`) y la partida está en `Assets/Juego/Scenes/Juego.unity`.

## Jugar

Abre este directorio en Unity Hub con la versión indicada y pulsa **Play** (empieza siempre en el menú; se desactiva en **Semestre Final ▸ Play empieza en el menú**), o ejecuta `../JuegoWindows/UltimaBala.exe`. En el menú, elige **JUGAR**: tras un fundido a negro llega la escena del **aula de profesores** (`Assets/SemestreFinal/Scenes/AulaProfesores.unity`): el jugador entra, el profesor aplaude de espaldas, su silla gira y, al sentarse, la partida empieza en `Juego`. La llegada se salta con Espacio, Enter o Escape. El menú admite teclado (W/S, flechas, Enter) y ratón. Los ajustes de volumen se cambian directamente en la pizarra con clic o flechas izquierda/derecha.

Durante la partida, pulsa con el ratón **el arma sobre la mesa** y después pulsa al rival o **la cruz de tu lado** para disparar. Pulsa tus objetos físicos para usarlos; después de pulsar adrenalina, pulsa el objeto rival que quieres robar. Pulsa el arma otra vez para cancelar una elección o **Escape** para volver al menú. En cada cambio de turno entrega el control al otro jugador y pulsa **Espacio** cuando esté listo. Tras la victoria, **R** inicia una revancha.

Se juegan hasta tres rondas con 2, 4 y 6 vidas. El primero en ganar dos rondas gana la partida. Cada carga contiene entre cuatro y ocho balas, con al menos una real y una de fogueo. Se anuncia la cantidad de cada tipo antes de actuar. Un fogueo disparado a uno mismo conserva el turno; los demás disparos lo ceden. Cuando se agota la carga, se recarga y ambos jugadores reciben hasta dos objetos nuevos, con un máximo de ocho.

## Objetos

- **Adrenalina:** roba y usa de inmediato un objeto del rival.
- **Bebida:** expulsa y revela la bala actual.
- **Esposas:** el rival pierde su próximo turno.
- **Lupa:** revela la bala actual al jugador activo.
- **Píldoras:** 50 % de curar hasta dos vidas; 50 % de perder una.
- **Teléfono:** revela una bala futura al azar.
- **Porro:** recupera una vida; ocupa el lugar del cigarro.

Las indicaciones breves en la parte inferior explican el objeto al pasar el ratón por encima. La información privada de la lupa y el teléfono desaparece antes del siguiente turno.

## Recursos y estructura

Se conservó `SemestreFinal`, el menú suministrado (v10: menú, aula de profesores con Raúl animado y la llegada; ver `Paquetes/SemestreFinal_v10/INSTRUCCIONES.md` en la raíz del repositorio). Los modelos y sonidos proporcionados están en `Assets/Juego/Models` y `Assets/Juego/Audio`. Se usan el modelo de pistola, balas y los objetos importables, además de música y efectos. La mesa muestra una silueta provisional de escopeta alrededor del modelo de pistola suministrado para que el arma resulte visible desde ambos asientos. Las esposas `.glb` no se importan de forma nativa en esta configuración; tienen un marcador provisional. El porro es una representación provisional de papel. Los personajes y sus animaciones también son provisionales. El juego funciona con esos marcadores.

`Assets/Juego/Scripts` contiene la lógica de partida, presentación y audio. `Assets/Juego/Editor` genera y valida las escenas. Los menús **Lacetania/Generar juego jugable**, **Lacetania/Validar juego** y **Lacetania/Compilar Windows** permiten repetir el proceso en el editor. `Tools/import_tmp_resources.py` incorpora los recursos esenciales de TextMeshPro preservando las referencias originales del menú.
