# Escenario de gameplay: aula de profesores

Propuesta del escenario principal de partida para **Unity 6 (6000.0.84f1) + URP**. Sigue la misma receta visual que el menú (`direccion-artistica-menu-principal.md`): paleta desaturada, texturas pequeñas en gris, luz con fuente visible, Render Scale 0,6 y `VP_Instituto_Base`.

> **Frase guía:** *"Es nuestra sala de profesores. Solo que es de noche, hay una mesa que no debería estar ahí y nadie debería estar jugando a esto."*

Referencias: dos fotografías del aula real (vista longitudinal y panorámica) y una captura de *Buckshot Roulette* (solo como referencia de puesta en escena: habitación cerrada, mesa central, dos lados enfrentados, cámara que cambia de lado).

---

## 1. Qué conservamos del aula real

Lectura de las fotos (medidas aproximadas, **hay que medir el aula**):

| Elemento | En las fotos | En el escenario |
|---|---|---|
| Planta | Rectangular y alargada, ~5 × 11 m, techo ~2,75 m | Igual. Eje largo = eje de la partida |
| Paredes | Gris claro con **zócalo burdeos** hasta ~0,9 m | Igual, con gotelé muy suave |
| Suelo | **Terrazo** gris moteado continuo | Textura de terrazo sin juntas |
| Techo | Losas grandes con juntas, regletas de un tubo en fila | Losas de 1,2 m y fila de 5 regletas |
| Ventanas | Ventana en la pared larga **solo al fondo**, con radiador y ordenadores debajo, y ventana del fondo con persiana | Igual (z 8–10,8) |
| Puertas | **Dos** en la pared de entrada: A a la derecha (abierta hacia dentro) y B a la izquierda (cerrada, con el split del aire encima); entre ellas, taquillas de 3 columnas | Igual. El jugador entra por la A |
| Mobiliario | Mesa corrida de madera clara con ordenadores bajo el corcho, mesa gris con 2 monitores, mesita junto a las taquillas, sillas de oficina negras | Igual |
| Almacenamiento | **Taquillas azules** de 5 filas (4 columnas en la pared derecha, 3 en la de entrada) con cajas encima, **archivador beige** con impresora, **armario rack** con cables naranjas | Igual |
| Rincón del café | **Encimera** de madera con microondas, hervidor, termo y papelera azul; **estantería de garrafas** y garrafas sueltas; **fuente de agua** | Igual |
| Arquitectura | **Pilar blanco** y **falso techo** (conducto) a lo largo de la pared del corcho | Igual |
| Decoración | Tablón de corcho con carteles, canaleta blanca de enchufes, radiador, señal de salida | Igual, con carteles inventados |
| Mesa redonda central | Mesa redonda blanca con pie de madera en cruz | **Se mantiene** en el centro; la mesa de juego va más al fondo |

Planta corregida con 9 fotos nuevas del aula real (2026-10-22): puertas, ventanas y muebles en su sitio.

**Eliminado o cambiado a propósito:** la persona del fondo de la panorámica, las marcas reales (cajas de tiendas online, logos de monitores, ropa de marca) y los nombres de los carteles. Se sustituyen por cajas lisas, monitores genéricos y textos inventados.

---

## 2. Tres alternativas de composición

### A. Mesa en el centro (eje largo del aula)
La mesa de juego ocupa el sitio de la mesa redonda, **alineada con el eje largo**. El jugador 1 queda de espaldas a la puerta y el jugador 2 de espaldas a la ventana del fondo. Todo el mobiliario sigue donde está.

- **Ventajas:** reproduce el encuadre de la foto 1 (fuga hacia la ventana del fondo, regletas convergiendo sobre la mesa): es **la imagen más reconocible del aula**. El jugador 2 tiene detrás la ventana nocturna, y el jugador 1 la puerta, el rack y las taquillas: cada lado tiene un fondo distinto y se distinguen al instante. La fila de regletas pasa justo por encima de la mesa.
- **Desventajas:** pasillos laterales de ~0,75 m entre la mesa y las sillas de los puestos: hay que mantener esos puestos despejados cerca de la mesa. Los planos laterales tienen poco espacio para la cámara.
- **Dos jugadores:** perfecto: enfrentados en el eje, la mesa entre ambos.
- **Cámaras:** general desde detrás del J1 (todo el aula de fondo), contraplanos J1/J2 por encima del hombro, plano de mesa desde la silla del J1, picados y contrapicados de tensión.
- **Unity:** **fácil**. Arquitectura simple, cero muebles nuevos salvo la mesa.

### B. Zona reorganizada junto a las ventanas
Se retira la mesa redonda y dos puestos del fondo para crear un rincón de juego junto a la ventana del fondo. La mesa queda **transversal** (los jugadores enfrentados a lo ancho del aula).

- **Ventajas:** zona más íntima y oscura. El ventanal queda pegado al jugador 2: la farola entra mucho en plano.
- **Desventajas:** se pierde el encuadre longitudinal de la foto 1 (lo más reconocible). Con 5 m de ancho y mesas corridas, la mesa transversal queda apretada. Hay que mover muebles: el aula se parece menos a sí misma.
- **Dos jugadores:** funciona, pero un jugador queda de espaldas a la pared del corcho y el otro casi pegado al ventanal.
- **Cámaras:** buen plano del J2 con la calle detrás. El plano general pierde profundidad (se ve una pared, no el aula).
- **Unity:** fácil–media (recolocar muebles, iluminar un rincón).

### C. Mesa de reuniones reutilizada en su sitio
Se aprovecha el punto de reunión que ya existe (la mesa redonda) y se cambia por una mesa de reuniones rectangular **en el mismo sitio y en orientación transversal**, entre las dos filas de puestos.

- **Ventajas:** narrativa muy creíble ("la mesa de reuniones de siempre"). Mínimo cambio de distribución.
- **Desventajas:** en transversal los jugadores tienen detrás las mesas corridas y los monitores: los dos fondos se parecen y cuesta saber quién es quién. Las sillas de los jugadores chocan con las de los puestos.
- **Dos jugadores:** se leen peor (fondos simétricos).
- **Cámaras:** contraplanos con fondos poco distintos, el plano general se ve de lado.
- **Unity:** fácil.

### Recomendación: **A**, con un ajuste de B

Se elige **A** porque cumple en orden las prioridades del encargo:

1. **Identidad:** es literalmente la foto 1 con una mesa nueva; no se mueve ningún mueble.
2. **Dos jugadores:** el eje largo da a cada uno un fondo propio (puerta/taquillas vs. ventana/noche).
3. **Mesa:** queda en el centro de la fuga visual y bajo la regleta principal.
4. **Luz:** una regleta a pleno rendimiento sobre la mesa y el resto más apagado consigue el contraste centro/periferia sin inventar fuentes.
5–7. Atmósfera, cámaras y viabilidad: ver abajo.

**Ajuste tomado de B:** la mesa está desplazada hacia el fondo (centro en z ≈ 8,3 de 11 m; el jugador 2 queda a ~1 m de la ventana), así el jugador 2 tiene **la ventana del fondo y la calle justo detrás**, y el tramo de la puerta queda para el plano general.

---

## 3. Planta de la propuesta (alternativa A)

```
                 VENTANA DEL FONDO (persiana medio bajada)          reloj 11:29
   z=11 ┌──────────────[==========]──────────────┐
        │ puesto                ← Jugador 2 (Raúl)        ║ VENTANA  │  → acera · FAROLA · calle
        │ mesa corrida  ┌────┐                            ║ mesa+PCs │
        │ + PCs         │MESA│   F3 (principal, sombras)  ║ radiador │
   z≈8  │               └────┘   ← Jugador 1            MESA GRIS (2 monitores)
        │ TABLÓN DE CORCHO                                TAQUILLAS 4×5 │
        │ (sobre los PCs)    ( MESA REDONDA )             mesita+monitor│
   z≈3  │ PILAR                                       GARRAFAS + cubo   │
        │ FUENTE DE AGUA                               ENCIMERA         │
        │ RACK (cables)                                (microondas,     │
        │ ARCHIVADOR [PUERTA B] TAQUILLAS 3×5 [PUERTA A]  hervidor, termo)│
   z=0  └──────────── aire acond. ──────────── salida ───┘ (A abierta hacia dentro)
        x=0 (pared del corcho, falso techo arriba)        x=5,2
```

- **Mesa de juego:** vieja mesa de reuniones de **madera oscura**, **1,3 × 1,05 m, casi cuadrada** (la de 1,8 m se veía muy estirada; proporción y cercanía tomadas de la referencia), con **reborde elevado de 4 cm** que enmarca la zona de juego y el centro más oscuro y gastado, altura **0,90 m** (más alta de lo normal: en el plano D el borde corta al jugador 2 por la cintura, el tablero domina y el rival queda "hundido"), tablero grueso con faldón y patas cuadradas. Superficie limpia para los objetos de la partida. (Con 2,0 m se veía demasiado larga desde la silla.)
- **Sillas:** las mismas sillas de oficina negras del aula; la del jugador 2 con **respaldo alto** para distinguir los lados en el plano general.
- **Jugadores:** de momento, maniquíes grises neutros (marcadores de posición, no son personajes).
- **Uso reciente, no abandono:** folios, archivadores, tazas, alguna silla separada de su puesto, cajas sobre las taquillas.

---

## 4. Iluminación (noche)

Regla del proyecto: **toda luz tiene un objeto que la produce**. Ambiente casi negro (`#0B0D10`).

| Fuente | Dónde | Comportamiento | Función en el plano |
|---|---|---|---|
| F3 · regleta principal | Sobre la mesa | Estable, sombras suaves | La mesa y los jugadores son lo más iluminado |
| F2 | Sobre las taquillas | Ráfagas irregulares (raras) | Inquietud en la periferia |
| F4 | Centro del aula, entre la puerta y la mesa | Bajada lenta cada pocos segundos | Respira detrás del jugador 1 |
| F1 | Junto a la puerta | Estable, tenue | Contraluz en la espalda del jugador 1 |
| F5 | Fondo | **Fundido** | Fondo oscuro para que la ventana y la farola se lean |
| Monitores | 2 de 6 encendidos | Reposo con "11:29", resplandor azulado corto | Puntos fríos en la penumbra |
| Señal de salida + luz de emergencia | Sobre la puerta | Verde tenue / blanca débil | Justifica la luz en el lado del jugador 1 |
| Farolas (4) | Frente al ventanal, tras la ventana del fondo y junto a cada edificio | Cálidas, cono hacia el suelo | Profundidad y contraste cálido/frío desde la mesa |
| Ventanas de vecinos | Edificios de enfrente y del fondo | Dos o tres encendidas | Vida cotidiana, lejana |

**Exterior:** desde la altura de los ojos, por las ventanas se ve sobre todo **fachadas**, no suelo, así que la calle se lee gracias a los edificios iluminados por sus farolas, el árbol a contraluz y un cielo azul muy oscuro (`#0C121B`) en vez de negro. La niebla empieza a 12 m: la calle se ve y el fondo se funde.

Las regletas parpadean con el mismo `FluorescentFlicker` del menú y el polvo en la luz (`LightDust`) se apaga con ellas.

**Relación con el menú:** el reloj de pared es el mismo del instituto, **sin el 11 y parado a las 11:29**, y el monitor en reposo muestra la misma hora. De noche, eso ya resulta raro sin mostrar nada paranormal.

---

## 5. Encuadres previstos (sin programar)

En la escena hay cinco cámaras **desactivadas** en `Camaras_Propuesta`, solo como referencia de composición:

| Plano | Posición | Qué muestra |
|---|---|---|
| **A · General** | Detrás y por encima del J1, de cara al fondo | Espalda del J1, mesa, J2 de frente, fila de regletas, ventana nocturna. Equivale a la foto 1 |
| **B · Jugador 1** | Por encima del hombro del J2 | J1 de frente; detrás, puerta, señal de salida, rack y taquillas |
| **C · Jugador 2** | Por encima del hombro del J1 | J2 de frente; detrás, ventanal, farola y calle |
| **D · Mesa** ⭐ | Desde la silla del J1, picado suave | **Plano principal elegido por el equipo.** La superficie de juego con el J2 y la ventana del fondo detrás |
| **E · Tensión** | A ras de mesa, contrapicado cerrado | El J2 con la regleta encima: plano corto para momentos clave |

---

### Escena de llegada (primera persona)

Al pulsar Play, la cámara del jugador 1 (`Intro_Llegada ▸ Camara_Jugador1_Intro`, componente `SeatIntro`) hace un recorrido de ~8,5 s:

1. Entra por la puerta, con las taquillas a la derecha y el aula al fondo.
2. Camina por el pasillo hacia la mesa, con balanceo de pasos.
3. Se para junto a su silla y la mira.
4. La aparta hacia atrás.
5. Pasa **por el lado** de la silla hasta el borde de la mesa.
6. Da un paso lateral al hueco entre la silla y la mesa, de cara a la mesa.
7. Se sienta **hacia abajo** con un pequeño hundimiento mientras la silla se acerca por debajo, y termina **exactamente en el plano D**. La cámara nunca atraviesa la silla.

Se salta con **Espacio, Enter o Escape**. Al terminar, el evento `onFinished` activa la cámara de juego (ver más abajo) y sirve para empezar la partida. Los puntos de paso están en `Intro_Llegada ▸ Recorrido` y se pueden mover en el editor; las duraciones están en el componente. El maniquí del jugador 1 se oculta durante el Play porque la cámara es el propio jugador.

### El rival: el profesor (idea 1, "mente maestra")

En la silla del rival está el profesor (`Zona_De_Juego ▸ Rival_Profesor`), **ya sentado esperando**:
- Pose fija exportada desde Blender (`Raul_sentado.blend` → `Art/Characters/Raul/Raul_Sentado.fbx`): recostado, yemas de los dedos juntas delante del pecho y barbilla algo bajada. Escala 0,91 (≈1,80 m de pie).
- **La cabeza sigue al jugador** (`HeadTracker` en `Raul_Cabeza`, pivote en la base del cuello): lento a propósito, con límites de 70° a los lados y 25° arriba/abajo.
- Ropa en colores planos de la paleta (camiseta negra, vaqueros, zapatillas, muñequera). Sin el estampado de la camiseta real.
- Para cambiar la pose: en Blender, posar `Raul_sentado.blend` y volver a exportar el FBX con el mismo nombre. El aula lo recoge al regenerarla.

### "La silla que gira" con aplauso (versión actual, animada con Mixamo)

Si existen los FBX de `Art/Characters/Raul/Mixamo/` (`Raul_Aplauso`, `Raul_Reposo`, `Raul_Apoyarse`), el aula usa el Raúl animado; si no, el modelo fijo de arriba.

1. Al entrar, la silla está **de espaldas, girada solo 30° a la derecha** (`startAngle` −150): Raúl **aplaude despacio** y en bucle. Suenan palmadas grabadas (`Art/Audio/Aplauso/Palmada_1…4.wav`, una al azar en cada evento `Palmada` de la animación, donde las manos se juntan).
2. A los **5 s** de empezar la llegada (el jugador aún va por el pasillo, mirándole de frente), deja de aplaudir y la silla **gira hasta quedar de cara** (2,4 s, se pasa 5° y frena). La cabeza empieza a seguir al jugador (`AnimatorLookAt`, IK). Durante el fundido entre animaciones no suena ninguna palmada.
3. Al sentarse el jugador, Raúl **se queda quieto y serio**, mirándole. (La animación `Apoyarse` sigue en el proyecto, desactivada: casilla `leanOnSeated` de `TeacherSequence`.)

- Ajustes (en `AulaProfesoresBuilder.PlaceAnimatedTeacher`): `TeacherBackAngle` (−150; 180 = totalmente de espaldas) y `spinAtSeconds` de `ChairSpin` (5; si es negativo, gira en el paso `spinAtStep`).
- Si se salta la intro, la silla aparece ya de cara. Si la intro se reinicia, vuelve a aplaudir de espaldas.
- La configuración de los FBX y el Animator Controller la hace `Editor/RaulMixamoSetup.cs` al generar el aula.

### Del menú a la partida

- **JUGAR** en el menú: la cámara mira hacia el aula, a 1 s funde a negro (0,8 s, también baja el sonido) y carga `AulaProfesores`, que aparece con un fundido de 1,2 s y empieza la llegada. Lo hacen `Runtime/Menu/PlayLauncher.cs` (en el objeto `MenuController`) y `Runtime/Gameplay/SceneTransition.cs`.
- Build Settings: `MainMenu` (0, escena inicial) y `AulaProfesores` (1). Se reconfiguran con **Semestre Final ▸ Unir menú y partida**.
- En el editor, **Play empieza siempre en el menú**, aunque esté abierta otra escena. Para probar el aula directamente: desmarcar **Semestre Final ▸ Play empieza en el menú**.

### Cámara de juego (sentado)

Al terminar la llegada, la misma cámara pasa a ser la de juego (`Runtime/Gameplay/SeatedLook.cs`), al estilo Buckshot Roulette:

- Posición fija en los ojos del jugador sentado (plano D): 1,42 m de alto, a 0,38 m del borde de la mesa. **FOV vertical 60°**, 16:9. Mira al centro de la mesa (≈24° hacia abajo); Raúl queda en el tercio superior.
- Se mira alrededor con **ratón o stick derecho**: hasta **55° a cada lado**, **35° hacia abajo** (la mesa) y **15° hacia arriba**. Movimiento suavizado; tras 2,5 s sin tocar nada, la vista vuelve despacio al frente. Cursor bloqueado.
- Para animar a Raúl viendo lo mismo que el jugador: **`Vista_Jugador_Raul.blend`** (zip `Vista_Jugador_para_animar`) tiene el aula, la cámara exacta (`Camara_Jugador`), las cámaras de los límites y el punto donde se sienta Raúl. Se regenera con `InstitutoExport.ExportPlayerView`.

## 6. Viabilidad en Unity 6

- **Todo es blockout con primitivas** y materiales de la paleta compartida; los modelos finales sustituyen a las cajas manteniendo nombre y posición.
- **Reutilizado del menú:** `InstitutoPalette`, texturas de detalle procedurales (terrazo, corcho, gotelé, madera, techo), `FluorescentFlicker`, `LightDust`, reloj `FrozenClock`, `VP_Instituto_Base`.
- **Nuevo y reutilizable en otros escenarios:** silla de oficina, puesto de trabajo (mesa + monitor + torre), taquillas parametrizables, pared con zócalo, ventana con montantes, farola, árbol low-poly.
- **Coste de render:** 5 regletas + 2 monitores + 3 luces pequeñas; solo 3 luces con sombra (F3, F4, farola). Sin shaders especiales.
- Generación: **Semestre Final ▸ Build Aula Profesores (propuesta)**. Renders de los encuadres: **Semestre Final ▸ Render Aula Profesores (encuadres)** (PNG en `Captures/`).

## 7. Pendiente y fase 2

- **Medir el aula real** (ancho, largo, alto, posición exacta de ventanas y puerta) y ajustar las constantes de `AulaProfesoresBuilder`.
- Modelos definitivos de mesa y sillas.
- **Fase 2 (no incluida a propósito):** silueta bajo la farola, figura en una ventana del edificio de enfrente, objetos que cambian de sitio. La farola y la ventana encendida del vecino ya están colocadas pensando en eso.
