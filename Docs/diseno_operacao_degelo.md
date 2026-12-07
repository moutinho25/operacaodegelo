# Operação: Degelo — Documento de diseño para programación

> Este documento es la referencia oficial del proyecto. Si algo contradice a otros documentos de la carpeta Docs, **manda este**.

## 1. Datos generales

- **Motor:** Unity, plantilla 2D.
- **Género:** side-scroller vertical 2D (el jugador desciende).
- **Contexto:** proyecto del Mestrado em Design e Desenvolvimento de Jogos Digitais (UBI, 2026). Plazo de 2 meses.
- **Protagonista:** Pátroclo Rigoberto, pingüino emperador.
- **Premisa:** Pátroclo cae por una grieta en la Antártida y solo puede seguir bajando hacia el núcleo de la Tierra, donde unos alienígenas cambiaformas (skinwalkers) incuban sus huevos y provocan el deshielo. Por el camino rescata pingüinos, pero algunos son infiltrados.
- **Core loop:** Descer → Deduzir → Preservar.
- **Tono:** contraste entre pingüinos adorables y horror alienígena con humor negro.

## 2. Reglas de trabajo

- **Idiomas:**
  - Respuestas de Claude y comentarios del código: en español.
  - Todo el texto visible en el juego (menús, interfaz, diálogos, informes): en **portugués de Portugal (pt-PT)**, nunca portugués de Brasil.
- **Somos principiantes:** explicar siempre paso a paso lo que hay que hacer en el editor de Unity.
- **Fase de greybox:** de momento solo formas simples (cuadrados, rectángulos, colores planos). Nada de sprites, animaciones ni arte final hasta que las mecánicas estén terminadas y probadas. El código debe permitir cambiar después los cuadrados por sprites sin reprogramar nada.
- **Trabajo por partes:** programar un sistema cada vez y probarlo en Unity antes de pasar al siguiente.
- **Valores ajustables:** todos los números de jugabilidad (velocidades, drenajes, probabilidades, etc.) deben poder ajustarse desde el Inspector.

## 3. Presupuesto de mecánicas (12 puntos, cerrado)

| Categoría | Mecánica | Puntos |
|---|---|---|
| Movimiento | Side-scroller horizontal/vertical | 2 |
| Inventario | Contextual | 3 |
| Recursos | Gestión de múltiples recursos | 3 |
| Puzzle | Puzzle basado en una regla | 2 |
| Progresión | Progresión automática | 1 |
| Diálogo | Lineal | 1 |
| Checkpoint | Checkpoint / respawn | 0 |
| **Total** | | **12** |

**Prohibido añadir mecánicas fuera de esta tabla:** nada de combate, IA de aliados en pantalla, cuerdas, lanzar piedras, planear, árboles de habilidades ni cooperativo.

## 4. Movimiento del jugador (2 pts)

Máquina de estados del controlador:

- **IDLE / WALK:** sobre superficie horizontal sólida.
- **FALL:** caída libre (al quedarse sin suelo). Velocidad de caída limitada.
- **WALL_SLIDE:** contacto con pared + mantener la tecla de agarre. Desliza frenado y gasta estamina física. Al soltar la tecla vuelve a FALL.
- **WALL_JUMP:** pulsar salto durante WALL_SLIDE. Impulso diagonal alejándose de la pared.

Controles: A/D o flechas para moverse, salto, y una tecla de agarre.

Variables principales: `moveSpeed`, `jumpForce`, `maxFallSpeed`, `slideFriction` (o velocidad de deslizamiento), `wallJumpForce`. Deben poder ser modificadas por la progresión automática.

**Cámara:** sigue al jugador mostrando aprox. 70 % de la vista hacia abajo y 30 % hacia arriba, para anticipar la caída.

## 5. Recursos (3 pts)

### Estamina física
- Rango de 0 al máximo actual (el máximo depende de los aliados, ver sección 6).
- Se gasta de forma continua en WALL_SLIDE.
- Si llega a 0, el jugador se suelta de la pared obligatoriamente.
- Se regenera al estar sobre suelo firme.

### Estamina de calor
- Rango 0–100. Baja siempre (cuenta atrás).
- Drenaje = drenaje base + extra según la profundidad (cuanto más abajo, más rápido).
- Se restaura al 100 % en el checkpoint al comer el helado del Científico Loco.
- Si llega a 0, el jugador muere y reaparece en el último checkpoint.

## 6. Progresión automática (1 pt)

- Cada aliado **sano** en la mochila aumenta la **estamina física máxima**.
- Al perder aliados (por contagio, por una purga equivocada o al morir), la estamina máxima baja de inmediato, el jugador **resbala más rápido** por las paredes y **salta con menos alcance**.
- Mientras haya un infiltrado contagiando, la barra de estamina cambia de verde a **morado y parpadea**.

## 7. Inventario contextual: la mochila (3 pts)

- Solo el protagonista aparece en pantalla. Los pingüinos rescatados se guardan en la mochila como individuos.
- **Sin límite de ranuras.**
- Se rescata a un pingüino al acercarse a él en una cornisa: salta dentro de la mochila.
- La mochila se abre con una tecla (el juego se pausa) y muestra a todos los pingüinos.
- Al seleccionar un pingüino se abre la ventana de inspección con dos acciones:
  - **Observar detalles** (inspeccionar rasgos).
  - **Purgar com picador de gelo** (expulsar).
- Datos de cada pingüino: identificador, especie (Adélia, Barbicha, Macaroni, Papua, Imperador — solo visual), si es infiltrado (oculto) y sus tres rasgos.

## 8. Rasgos, infiltrados y deducción (2 pts)

### Rasgos inspeccionables

| Rasgo | Normal | Anomalía (infiltrado) |
|---|---|---|
| Ojos | Ojos negros redondeados, parpadeo vertical | Parpadeo horizontal o pupila dilatada sin reflejo |
| Respiración | El pecho sube y baja, exhala vaho | Pecho inmóvil, sin vaho |
| Garras | Tres garras por pata, aletas flexibles | Cuatro garras asimétricas o codo invertido |

### Desbloqueo acumulativo
- Los rasgos se desbloquean con los informes del Científico Loco: primero **ojos**, después **respiración**, después **garras**.
- Cada desbloqueo se suma a los anteriores (en el segundo tramo se revisan ojos y respiración, etc.).
- En la ventana de inspección, los rasgos no desbloqueados aparecen **bloqueados**.

### Infiltrados
- Cada infiltrado tiene, al azar, **una o más** anomalías.
- Puede haber **varios infiltrados a la vez** con anomalías diferentes.
- La probabilidad de que un rescatado sea infiltrado, y de cada anomalía, es ajustable.
- **Regla de justicia:** todo infiltrado (también los infectados por contagio) tiene **siempre al menos una anomalía en un rasgo ya desbloqueado** en el momento en que aparece o se infecta. Puede tener otras en rasgos bloqueados, pero nunca es indetectable.

### Purga
- Si el jugador purga a un infiltrado: se elimina de la mochila con la animación de revelación alienígena.
- Si purga a un pingüino sano: muere un aliado real y el infiltrado sigue escondido.

### Contagio
- **No hay temporizador de detección.**
- Si el jugador sale de un checkpoint con infiltrados sin purgar, durante el siguiente tramo empiezan a **infectar** a los aliados sanos.
- Cada nuevo infectado también contagia, así que la propagación se acelera.
- El ritmo de contagio es ajustable desde el Inspector.

## 9. Diálogo lineal (1 pt)

- Cajas de texto secuenciales (Siguiente → Siguiente).
- Se usan solo para: rescates de aliados, conversaciones con el Científico Loco e informes con pistas.
- Textos en pt-PT. Deben ser fáciles de editar sin tocar código.

## 10. Checkpoints y respawn (0 pts)

- En cada checkpoint está el Científico Loco: entrega el helado (calor al 100 %), el diálogo y el informe que desbloquea el siguiente rasgo.
- El checkpoint guarda el punto de reaparición.
- Al morir (calor a 0 o caída mortal), el jugador reaparece en el último checkpoint y **pierde un porcentaje de los pingüinos** de la mochila (ajustable). Mantiene el progreso del descenso.

## 11. Estructura de la demo

1. **Prólogo – Monte Vinson:** Pátroclo persigue una piedra, resbala y cae por una grieta. No puede volver a subir.
2. **Nivel 1 – A Falha Inicial:** grietas estrechas, hielo azul. Rescata a un pingüino Adélia.
3. **Checkpoint 1 – Posto do Cientista Louco:** primer encuentro, helado, advertencia sobre los infiltrados. Desbloquea **ojos**.
4. **Nivel 2 – A Garganta do Degelo:** hielo que gotea, cascadas, barro y musgo. Rescata a 2 pingüinos más. Aviso de que hay un infiltrado contagiando (barra morada).
5. **Checkpoint 2 – Oficina de Autópsia:** informe sobre la respiración. Desbloquea **respiración**. Primera purga.
6. **Nivel 3 – O Limiar de Névoa:** niebla densa en el tercio inferior de la pantalla. Solo niebla y diseño de niveles, sin mecánicas nuevas.
7. **Final de la demo:** cornisa con grabados antiguos, la niebla se abre un instante, se ve el abismo. Fundido a negro, logo y agradecimiento.

## 12. Niebla (Nivel 3)

Capa visual que oscurece la parte inferior de la pantalla y se va disipando a medida que el jugador baja, para que las plataformas aparezcan poco a poco.

## 13. Escenas

- `MainMenu`
- `GameScene`
- `GameOver`

## 14. Orden de desarrollo

1. Controlador del jugador (máquina de estados) + cámara.
2. Estamina física.
3. Estamina de calor + checkpoints y respawn.
4. Mochila + progresión automática.
5. Infiltrados, rasgos y purga.
6. Contagio.
7. Diálogos.
8. Niebla.
9. Menús y escenas.
10. Arte, sonido y pulido.

## 15. Decisiones pendientes

- El guion de la demo solo tiene dos checkpoints, pero hay tres rasgos. Falta decidir cuándo se desbloquean las **garras** (por ejemplo, un tercer informe al inicio del Nivel 3 o un tercer checkpoint).
