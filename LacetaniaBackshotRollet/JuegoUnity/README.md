# Última Bala

Proyecto local para **Unity 6 6000.0.84f1**. Dos personas juegan por turnos en el mismo ordenador. La escena inicial es `Assets/SemestreFinal/Scenes/MainMenu.unity`; la partida está en `Assets/Juego/Scenes/Juego.unity`.

## Jugar

Abre este directorio en Unity Hub con la versión indicada y pulsa **Play** desde la escena del menú, o ejecuta `../JuegoWindows/UltimaBala.exe`. En el menú, elige **JUGAR** para iniciar la partida local. El menú admite teclado (W/S, flechas, Enter) y ratón. Los ajustes de volumen se cambian directamente en la pizarra con clic o flechas izquierda/derecha.

Durante la partida, pulsa **el arma sobre la mesa**, elige al rival con el brillo rojo o baja el ratón a tu zona para apuntarte a ti con el brillo azul y confirma con **A**, con el texto luminoso **DISPARAR** de la izquierda, con un segundo clic en ese objetivo o con **Enter**. **D** o el texto de la derecha permiten cambiar el objetivo. Las dos opciones se presentan como letras y texto con un resplandor suave, sin paneles ni recuadros de botón. Elegir un objetivo no gasta balas ni causa daño. Puedes cambiar de objetivo; **Escape** vuelve a la selección y pulsar el arma la deja sobre la mesa. Desde la mesa, **Escape** vuelve al menú.

Cada carga se muestra durante un mínimo de tres segundos y permanece visible hasta que pulses **Espacio, Enter o clic** para comenzar. La recogida del arma y el encuadre terminan antes de seleccionar; la confirmación se habilita tras una breve pausa de 0,75 s que evita disparos por doble clic involuntario. Después del disparo se presenta la reacción y las vidas, se dejan 2,2 s de pausa adicional y entonces se anuncia quién continúa. Los comentarios aparecen en momentos concretos y evitan repeticiones seguidas.

Pulsa tus objetos físicos para usarlos. La cámara se acerca, el objeto se manipula y después se muestra el resultado antes de devolver el control. **La lupa y el teléfono muestran su información durante cinco segundos** y después la cámara vuelve sola a la mesa. La pista se oculta antes de recuperar el control; no hay que pulsar nada para cerrar el acercamiento. Tras pulsar adrenalina, elige el objeto rival que quieres robar; si revela información, se aplica la misma lectura privada. Las elecciones de arma y objetivo siguen sin cuenta atrás; los acercamientos de los objetos terminan automáticamente.

En cada cambio de turno entrega el control al otro jugador y pulsa **Espacio, Enter o clic** cuando esté listo. Tras la victoria, **R** inicia una revancha.

Se juegan hasta tres rondas con 2, 4 y 6 vidas. El primero en ganar dos rondas gana la partida. Cada carga contiene entre cuatro y ocho balas, con al menos una real y una de fogueo. Se anuncia la cantidad de cada tipo antes de actuar. Un fogueo disparado a uno mismo conserva el turno; los demás disparos lo ceden. Cuando se dispara o expulsa la última bala real, se inicia automáticamente una nueva recarga al terminar de presentar la acción, aunque queden balas de fogueo. Se descarta ese fogueo restante. La primera ronda se juega entera sin objetos. A partir de la segunda, cada carga reparte hasta dos objetos nuevos a cada jugador, con un máximo de ocho. El final de ronda o partida tiene prioridad sobre la recarga.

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

Se conservó `SemestreFinal`, el menú suministrado. Los modelos y sonidos están en `Assets/Juego/Models` y `Assets/Juego/Audio`. Raúl es el personaje final del segundo asiento, sustituyendo al tanque; Guille es el modelo definitivo del primer asiento y sustituye completamente a Hinata. La pistola, las balas y los objetos utilizan los modelos suministrados.

Raúl conserva sus texturas y la toma de Blender de 104 fotogramas a 30 FPS: recoge el arma, mantiene la pose mientras eliges objetivo, dispara en el fotograma 55 y devuelve el arma. El disparo propio adapta el brazo con IK. Sonido, fogonazo y daño se activan en el mismo instante. La cámara muestra la acción desde el hombro o de lado para el disparo propio y vuelve al asiento al terminar. Ambos jugadores tienen brazos visibles en primera persona.

Los originales se guardan fuera de Assets en `../ModelImports/Raul`: el modelo del ZIP en `source/` y la animación en `Raul_animacion_original.blend`. `Tools/export_raul.py` genera el FBX con el rig horneado y extrae las texturas sin ejecutar los scripts incrustados en Blender. Las animaciones de Raúl se muestrean desde `RaulAnimation`; `RaulImport` reconstruye los materiales por nombre, los brazos y la configuración del importador. El tanque se conserva únicamente como recurso retirado en `../ModelImports/Tank/retired-unity`, fuera del proyecto de Unity.

Para repetir la prueba de integración, ejecuta Unity con `-batchmode -projectPath <ruta de JuegoUnity> -executeMethod Lacetania.Editor.RaulPlayModeQA.Run -logFile <ruta del log>` (sin `-quit`, porque la prueba entra en Play Mode y sale al terminar). Comprueba recogida, cancelación, clics en ambos objetivos y el arma, disparos reales/de fogueo y la sincronización del fotograma 55. Las capturas de ejecución se guardan en `../CapturasQA/Play_*.png`.

`Assets/Juego/Scripts` contiene la lógica de partida, presentación y audio. `Assets/Juego/Editor` genera y valida las escenas. Los menús **Lacetania/Generar juego jugable**, **Lacetania/Validar juego** y **Lacetania/Compilar Windows** permiten repetir el proceso en el editor. `Tools/import_tmp_resources.py` incorpora los recursos esenciales de TextMeshPro preservando las referencias originales del menú.

## Aula provisional (referencia de escala)

La partida utiliza el escenario proporcionado en `Aula_y_Raul_para_animar.zip`. Los originales están en `../ModelImports/Aula/source`. `Tools/import_aula.py` extrae únicamente el arte y una copia de la escena, con GUID propios, en `Assets/Juego/Environment/Aula/Source`; no sustituye el menú, los paquetes de Unity ni el rig animado de Raúl. Los scripts de llegada incluidos en el ZIP se conservan como referencia fuera de Assets y no controlan la partida.

`AulaEnvironment` incorpora el mobiliario, la arquitectura, la iluminación y el exterior a la escena jugable. La mesa suministrada se conserva a escala real: 1,05 m de ancho, 1,30 m de fondo y superficie a 0,902 m. Se centra en X/Z = 0 para colocar las interacciones. Las sillas se acercan hasta Z = ±0,92 m; Raúl utiliza una escala de 0,91 (equivalente a 1,80 m de pie). El rig adapta las manos a la mesa y los pies al suelo sin sustituir la animación de disparo.

El inventario de cada jugador ocupa primero los extremos laterales de su mitad de la mesa. Las posiciones interiores se ocupan cuando tiene más de cuatro objetos. El tamaño máximo es de 11,5 cm. Las vidas, las marcas de disparo propio, el arma y la presentación de balas se adaptan al tablero. Las vistas de ambos asientos y los acercamientos a objetos, vidas, recarga y disparo se ajustan a estas medidas. `RaulPlayModeQA.Run` comprueba los 16 objetos desde ambos lados y los recorridos de recogida, cancelación y disparo.

Este aula sigue siendo una versión de trabajo. Para cambiar su diseño, conservar el original del ZIP y actualizar la copia de escenario o volver a importar la siguiente versión antes de regenerar la partida; el montaje del juego está separado en `AulaEnvironment` y `BuildPlayableProject`.


## Comprobar el ritmo de juego

`Lacetania.Editor.PacingPlayModeQA.Run` entra en Play Mode y verifica el flujo real de `GameScreen`: observación inicial con inicio manual y recarga automática al acabar las balas reales, selección/cambio/cancelación sin disparo, opciones laterales A/D y clic, confirmación y bloqueo de dobles clics, lectura privada temporizada y retorno automático de lupa/teléfono y adrenalina, pausas tras consumibles y disparos, conservación del turno por fogueo propio, previsualización de objetivos de Raúl, cambio de turno y victoria diferidos. Ejecutar con `-batchmode -projectPath <ruta de JuegoUnity> -executeMethod Lacetania.Editor.PacingPlayModeQA.Run -logFile <ruta del log>`, sin `-quit`; la prueba cierra Unity al terminar. Las reglas de daño, objetos y rondas siguen en `MatchState`.


`Lacetania.Editor.PacingPlayModeQA.Preview` prepara una captura real de Game View con las opciones luminosas, incluidas las letras y el texto de IMGUI. Se ejecuta sin `-batchmode` y guarda `../CapturasQA/Opciones_Disparo.png`; las pruebas de flujo siguen usando `PacingPlayModeQA.Run`.


## Corrección de brazos y manos de Raúl

El ajuste de codos usa el lado anatómico de los hombros y conserva el plano de flexión de la toma, en lugar de invertir los brazos con los ejes del FBX. Las muñecas se mantienen por encima del tablero y el arma sigue el agarre de la mano resuelta. El ajuste conserva el plano de flexión y la cadena de deformación original del antebrazo para evitar el retorcimiento de su malla. El disparo propio se sostiene frente a la barbilla en vez de forzar la muñeca hacia la sien. El cambio entre rival/disparo propio y la cancelación mezclan las poses de forma continua. Los brazos de primera persona usan la misma postura corregida sin una elevación adicional.

`Lacetania.Editor.RaulArmReview.Rebuild` regenera la escena y comprueba 520 poses (104 fotogramas y cinco mezclas de objetivo), separación de antebrazos, altura de muñecas, posición/orientación del agarre y continuidad al cambiar objetivo o cancelar. Genera capturas de frente, de perfil y de primera persona en `../CapturasQA/Brazos`. Ejecutar con `-batchmode -projectPath <ruta de JuegoUnity> -executeMethod Lacetania.Editor.RaulArmReview.Rebuild -logFile <ruta del log>`, sin `-quit`.

## Guille definitivo

Se utiliza la malla y el rig compatibles de `Guille_final.blend`, con sus UV, texturas incrustadas, colores originales y escala uniforme. Los dos originales suministrados están en `../ModelImports/Guille`. `Tools/export_guille.py` comprueba la compatibilidad de las posiciones de reposo y exporta una copia independiente del rig y la toma de referencia de Raúl. Los controles IK del rig de origen de Guille tenían ajustes distintos, por lo que la exportación usa una copia compatible del rig de referencia con los pesos originales de Guille.

`GuilleImport` genera el FBX configurado, los materiales, el prefab y los brazos propios. Guille utiliza el mismo componente de muestreo `RaulAnimation`, con su propia toma, arma y huesos. El proyecto controla los fotogramas y las transiciones por código, como en Raúl. `TableView` ejecuta las mismas secuencias para ambos asientos y `TableCameraRig` refleja el encuadre para Guille. Los archivos originales de Raúl y su componente de animación se conservan sin cambios.

`Lacetania.Editor.RaulArmReview.Guille` comprueba 520 poses y las transiciones continuas de objetivo y cancelación. Las capturas están en `../CapturasQA/Guille`. `RaulPlayModeQA.Run` comprueba los ocho casos de disparo de ambos personajes, reales y de fogueo, propios y al rival. Los antiguos recursos de Hinata se han retirado de Assets y están archivados en `../ModelImports/Hinata/Retirado_de_Unity`.