# Vista del jugador: para animar a Raúl (Semestre Final)

Este archivo sirve para animar a Raúl viendo **exactamente lo que verá el jugador en el juego**.

## Qué hay

| Archivo | Qué es |
|---|---|
| `Vista_Jugador_Raul.blend` | Abre esto (Blender 5.2). Aula, cámara del jugador y referencias |
| `vista_unity.png` | Lo que se ve en el juego (Unity) |
| `vista_blender.png` | Lo mismo desde la cámara del .blend (deben coincidir) |
| `AulaProfesores.obj/.mtl`, `Raul_Referencia_Unity.obj/.mtl`, texturas | Lo que usa el .blend (por si hay que volver a importarlo) |
| `camara_jugador.json` | Los números de la cámara (por si los necesitáis en otro programa) |

## Cómo usarlo

1. Abre `Vista_Jugador_Raul.blend`.
2. Trae a tu Raúl animado: **File ▸ Append** → tu `.blend` → `Object` → el rig y la malla de Raúl.
3. Colócalo en el **empty `Raul_Origen_mira_hacia_flecha`**: misma posición y que mire hacia donde apunta la flecha (hacia el jugador).
   - `Raul_Referencia_Unity` (en alambre) es Raúl tal como está ahora en el juego, sentado en la silla: úsalo para ajustar la altura y luego ocúltalo.
4. Pulsa **Numpad 0** para mirar por `Camara_Jugador` y anima mirando por ahí.

## La cámara del jugador

- Sentado al otro lado de la mesa, ojos a **1,42 m** del suelo, a **38 cm** del borde de la mesa.
- **FOV vertical 60°**, pantalla **16:9** (1280×720). Mira al centro de la mesa (unos 24° hacia abajo): Raúl queda en el tercio de arriba, de pecho para arriba por encima de la mesa.
- La mesa: **1,05 m de ancho × 1,30 m de largo**, **0,90 m de alto**, con un borde de 4 cm.
- El jugador puede **girar la cabeza**: 55° a cada lado, 35° hacia abajo y 15° hacia arriba. Al soltar el ratón, vuelve sola al frente. Las cámaras ocultas `Limite_Izquierda/Derecha/Arriba/Abajo` muestran hasta dónde llega la vista.

## Consejos para que se lea bien desde esa cámara

- **Lo importante, por encima de la mesa y en el centro.** Desde los ojos del jugador, la mesa tapa a Raúl de cintura para abajo: piernas y pies no se ven nunca.
- **La pistola, en un plano que se lea:** si apunta hacia el jugador, que el cañón se vea de frente o algo ladeado, porque totalmente de frente es solo un círculo. Al cogerla y dejarla, que pase por encima de la mesa, no por el lado.
- **Movimientos contenidos:** Raúl está serio. Mejor pocos movimientos claros que muchos pequeños; los vaivenes constantes parecen un flan.
- **No salir del encuadre:** si sube la mano (por ejemplo, la pistola a la cabeza), comprueba que no se corta por arriba con la cámara al frente.
- **Ritmo:** las animaciones en bucle (esperar, respirar) que empiecen y terminen en la misma pose.

## Para pasarlo a Unity

- Exportar **FBX**, una animación por archivo (o con nombres claros), con el **mismo esqueleto** que el resto de Raúl.
- La pistola: como objeto aparte, hijo del hueso de la mano (o decidme y la ponemos en Unity).
- Escala real (1,80 m de pie) y Raúl mirando hacia **−Y** en Blender (lo normal).
