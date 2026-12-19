# Operação: Degelo — CLAUDE.md

> **Referencia oficial:** [Docs/diseno_operacao_degelo.md](../Docs/diseno_operacao_degelo.md).
> Este archivo es solo un resumen. Si algo de aquí (o de cualquier otro documento de `Docs/`) contradice ese documento, **manda el documento de diseño**. Consultarlo antes de programar cualquier sistema.

## Datos generales

- Unity 6 (6000.6), plantilla 2D (URP 2D). Input System nuevo (`activeInputHandler: 1`): **no usar `UnityEngine.Input`**, usar `UnityEngine.InputSystem`.
- Side-scroller vertical 2D: el jugador **desciende**.
- Proyecto del Mestrado em Design e Desenvolvimento de Jogos Digitais (UBI, 2026). Plazo: 2 meses.
- Protagonista: Pátroclo Rigoberto, pingüino emperador, que baja hacia el núcleo de la Tierra, donde alienígenas cambiaformas incuban huevos y provocan el deshielo. Rescata pingüinos; algunos son infiltrados.
- Core loop: **Descer → Deduzir → Preservar**. Tono: pingüinos adorables + horror alienígena con humor negro.
- Scripts en `Assets/_Scripts/`.

## Reglas de trabajo (sección 2, obligatorias)

- **Idiomas:**
  - Respuestas de Claude y comentarios del código: **en español**.
  - Todo el texto visible en el juego (menús, interfaz, diálogos, informes): **portugués de Portugal (pt-PT)**, nunca portugués de Brasil.
- **Somos principiantes:** explicar siempre **paso a paso** lo que hay que hacer en el editor de Unity.
- **Fase de greybox:** de momento solo formas simples (cuadrados, rectángulos, colores planos). Nada de sprites, animaciones ni arte final hasta que las mecánicas estén terminadas y probadas. El código debe permitir cambiar después los cuadrados por sprites **sin reprogramar nada**.
- **Trabajo por partes:** programar un sistema cada vez y probarlo en Unity antes de pasar al siguiente.
- **Valores ajustables:** todos los números de jugabilidad (velocidades, drenajes, probabilidades, etc.) deben poder ajustarse desde el **Inspector**.

## Presupuesto de mecánicas (sección 3: 12 puntos, cerrado)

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

## Resumen de sistemas (detalles en el documento oficial)

- **Movimiento (§4):** máquina de estados IDLE/WALK, FALL (caída con velocidad máxima), WALL_SLIDE (pared + tecla de agarre, desliza frenado, gasta estamina física), WALL_JUMP (salto desde WALL_SLIDE, impulso diagonal alejándose). Variables `moveSpeed`, `jumpForce`, `maxFallSpeed`, velocidad de deslizamiento, `wallJumpForce`, modificables por la progresión. Cámara: ~70 % de vista hacia abajo, 30 % hacia arriba.
- **Recursos (§5):** estamina física (gasta en WALL_SLIDE, a 0 suelta la pared, se regenera en suelo; máximo según aliados) y estamina de calor (0–100, baja siempre, más rápido cuanto más profundo; helado en checkpoint la pone a 100; a 0 = muerte).
- **Progresión automática (§6):** cada aliado sano sube la estamina máxima; perder aliados la baja, resbala más rápido y salta menos. Con infiltrado contagiando, barra morada parpadeante.
- **Mochila (§7):** inventario contextual sin límite; rescate al acercarse; se abre con tecla (pausa); inspección con "Observar detalhes" y "Purgar com picador de gelo".
- **Rasgos e infiltrados (§8):** ojos → respiración → garras, desbloqueo acumulativo por informes. Regla de justicia: todo infiltrado tiene al menos una anomalía en un rasgo ya desbloqueado. Purga correcta/errónea. Contagio sin temporizador, solo al salir de un checkpoint con infiltrados.
- **Diálogo lineal (§9):** cajas secuenciales, textos pt-PT editables sin tocar código.
- **Checkpoints (§10):** Científico Louco, helado, informe; respawn pierde un % ajustable de pingüinos.
- **Escenas (§13):** `MainMenu`, `GameScene`, `GameOver`.

## Orden de desarrollo (sección 14)

1. Controlador del jugador (máquina de estados) + cámara. ← **hecho**: `Assets/_Scripts/Player/PlayerController.cs`, `Assets/_Scripts/Camera/CameraFollow.cs`
2. Estamina física. ← **hecho**: `Assets/_Scripts/Player/PhysicalStamina.cs` (bloquea el agarre vía `PlayerController.GrabAllowed`; máximo modificable con `MaxStamina`), `Assets/_Scripts/UI/StaminaBar.cs` (aviso morado con `SetInfectionWarning`).
3. Estamina de calor + checkpoints y respawn. ← **hecho y probado**: `Assets/_Scripts/Player/HeatStamina.cs` (drenaje base + extra por profundidad), `Assets/_Scripts/Player/PlayerRespawn.cs` (muerte por calor 0 o caída > `fatalFallHeight` sin frenar en pared; eventos `OnDied`/`OnRespawned`; `penguinLossOnDeath` para la mochila), `Assets/_Scripts/Level/Checkpoint.cs` (trigger; evento `onFirstVisit` para diálogo/informe), `Assets/_Scripts/Level/DeathZone.cs` (trigger que mata: vacío, abismos), `Assets/_Scripts/UI/HeatBar.cs`.
4. Mochila + progresión automática. ← **hecho y probado** (reaparición de pingüinos perdidos probada el 27/10): `Assets/_Scripts/Backpack/PenguinData.cs` (datos: id + especie; el paso 5 añade infiltrado y rasgos), `Assets/_Scripts/Backpack/Backpack.cs` (lista sin límite, eventos `OnPenguinAdded`/`OnPenguinRemoved`/`OnChanged`, pierde `penguinLossOnDeath` redondeado hacia arriba en `OnRespawned`), `Assets/_Scripts/Backpack/AllyProgression.cs` (por aliado: +estamina máx., −`wallSlideSpeed`, +% salto; toma como base los valores del Inspector al empezar), `Assets/_Scripts/Level/PenguinPickup.cs` (trigger de rescate, evento `onRescued`), `Assets/_Scripts/UI/BackpackUI.cs` (Tab / I / botón norte del mando, pausa con `Time.timeScale = 0`, crea los cuadrados por código, evento `OnPenguinSelected` para el paso 5; nombres de especie pt-PT en el Inspector).
5. Infiltrados, rasgos y purga. ← **hecho y probado** (27/10): `PenguinData` (infiltrado + anomalías por `PenguinTrait`), `Assets/_Scripts/Backpack/TraitUnlocks.cs` (rasgos desbloqueados, en `Jugador`), `Assets/_Scripts/Backpack/InfiltratorRules.cs` (probabilidades + regla de justicia; `Infect()` servirá para el contagio), `Backpack.Purge` (evento `OnPenguinPurged`), `Checkpoint.traitsToUnlock`, `PenguinPickup.infiltratorMode`, `Assets/_Scripts/UI/PenguinInspectionUI.cs` (texto de rasgos + botones Observar/Purgar), `Assets/_Scripts/UI/MessagePopup.cs` (aviso temporal del informe, se llama desde `Checkpoint.onFirstVisit`).
6. Contagio. ← **hecho y probado** (27/10): `Assets/_Scripts/Backpack/Contagion.cs` (en `Jugador`; `secondsPerInfection` por infiltrado; `IsSpreading`; evento `OnPenguinInfected`), `Checkpoint` avisa al entrar/salir (`SetInCheckpoint`), `StaminaBar.contagion` pone la barra morada.
7. Diálogos.
8. Niebla.
9. Menús y escenas.
10. Arte, sonido y pulido.

## Decisiones pendientes

- Solo hay dos checkpoints pero tres rasgos: falta decidir cuándo se desbloquean las **garras**.

## Decisiones tomadas (no están en el documento de diseño)

> **Ahorro de tokens:** este archivo se carga en cada sesión. Aquí solo una línea corta por decisión; los detalles (rutas de dibujos, recortes, valores, historia) van en [historial.md](historial.md), que se lee solo cuando hace falta.

- **Salto desde el suelo:** existe (`jumpForce`), pero no tiene estado propio: pasa directamente a FALL ("en el aire").
- **Control en el aire (27/10, a petición del usuario):** el salto mantiene su dirección. Pulsando, la velocidad horizontal cambia poco a poco (`airAcceleration`, en unidades/s²; con 0 no se puede cambiar). Sin pulsar nada se conserva el impulso, también el del salto de pared. Sustituye a `airControl`.
- **Controles:** A/D o flechas para moverse, Espacio para saltar, Shift izquierdo (mantener) para agarrarse. También funciona con mando. Las teclas se definen en `PlayerController.CreateInputActions()`.
- **Estamina física:** cada WALL_JUMP cuesta una cantidad fija. Al agotarse, el jugador se suelta y no puede agarrarse hasta recuperar `minToRegrab`. Se regenera solo en IDLE/WALK.
- **Caída mortal:** muere si cae más de `fatalFallHeight` (12) sin frenar; agarrarse a una pared reinicia la cuenta. Además, `DeathZone` mata al tocarla (vacío, abismos).
- **Reaparición:** el jugador vuelve con el calor **y** la estamina física llenos.
- **Textos de la interfaz (pt-PT):** la barra de estamina dice "Resistência" y la de calor dice "Calor". Los dos textos se pueden cambiar desde el Inspector.
- **Progresión** → detalle en [historial.md](historial.md)
- **Pingüinos perdidos al morir:** si se pierden y el jugador no ha llegado a un checkpoint nuevo desde que los rescató, vuelven a aparecer en su sitio (`PenguinPickup.respawnIfLost`, evento `Backpack.OnPenguinsLostOnDeath`). Los rescatados antes del checkpoint actual se pierden para siempre.
- **Rasgos en greybox:** se describen con texto (pt-PT, editable en `PenguinInspectionUI`). Qué rasgos desbloquea cada checkpoint se elige en su Inspector (`traitsToUnlock`), así que la decisión de las garras no bloquea el código.
- **Infiltrados sin rasgos desbloqueados:** antes del primer informe nadie puede ser infiltrado (sería indetectable).
- **Contagio (27/10)** → detalle en [historial.md](historial.md)
- **Purga:** es inmediata, sin confirmación. Muestra un texto según el pingüino fuera infiltrado o sano.
- **Pingüino perdido y rescatado otra vez:** vuelve el mismo pingüino, con los mismos datos.
- **Rendimiento:** el Rigidbody2D del jugador debe tener `Interpolate = Interpolate`, porque si no la cámara da tirones. Además, si `Jugador` está seleccionado durante el Play, el Inspector se redibuja sin parar y el juego va a tirones (comprobado el 27/10). Es cosa del editor y no pasa en la build: para probar, mejor no tener nada seleccionado.
- **Sprites de caminar antes de tiempo (04/11, a petición del usuario; excepción a la regla de greybox)** → detalle en [historial.md](historial.md)
- **Arte del Escenario 1 (03/12, a petición del usuario; otra excepción al greybox)** → detalle en [historial.md](historial.md)
- **Arte del Escenario 2 (04/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Arte del Escenario 3 (04/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Nivel 1 por piezas (10/12)** → detalle en [historial.md](historial.md)
- **Pieza 9 del Nivel 1 (13/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Fondos del Nivel 1 con parallax (12/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Colliders ajustados al arte (04/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Muerte por caída animada (12/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **HUD dibujado (12/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Atascado "en el aire" y sombra hundida (12/12, arreglo)** → detalle en [historial.md](historial.md)
- **Sombra del jugador (03/12, a petición del usuario; solo visual)** → detalle en [historial.md](historial.md)
- **Partículas del pingüino (12/12, a petición del usuario; solo visual)** → detalle en [historial.md](historial.md)
- **Subida encadenando saltos de pared (12/12, tras revisar Shift / Shift+Espacio)** → detalle en [historial.md](historial.md)
- **Mirar abajo (30/11, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Límites laterales de la cámara (12/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Zoom tipo Silksong (30/11):** el zoom se pone en `CameraFollow.cameraSize` (por defecto 3, el pingüino ocupa ~1/6 de la pantalla); sobrescribe el Size del componente Camera.
- **Respirar al estar quieto (13/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Dormirse (10/12, a petición del usuario; solo visual)** → detalle en [historial.md](historial.md)
- **Pingüinos NPC dibujados (13/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Colgarse de bordes (12/12, a petición del usuario; parte del movimiento, no es mecánica nueva del presupuesto)** → detalle en [historial.md](historial.md)
- **Dibujo de la mochila (13/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Mochila:** se abre/cierra con Tab o I. Mientras está abierta, `PlayerController` no lee la entrada.
- **Convención de código:** los nombres de clases y variables están en inglés y los comentarios en español. Los sistemas se comunican por eventos C# (`OnStateChanged`, `OnDied`, `OnRespawned`...) para que cada uno se pueda probar por separado.

## Estado actual y próxima sesión

- Historial de sesiones de octubre (escena TestMovimiento, pasos 3-6): ver [historial.md](historial.md).
- **⚠️ PRÓXIMA SESIÓN — cuando el usuario diga "seguir":** abrir [pendiente_unity.md](pendiente_unity.md) y empezar por la **parte 0**: probar el nuevo control en el aire (`airAcceleration`). Después, la **Parte A** (prefabs; las instrucciones clic a clic ya se le dieron el 27/10, pero no las hizo). Una parte cada vez.
- **Lo siguiente (decidido el 27/10):** el usuario va a **construir primero los niveles** de §11 en `GameScene`, y **después** haremos el paso 7 (diálogos). Guía en [pendiente_unity.md](pendiente_unity.md): empezar por la parte marcada con ⏭️. Antes de programar los diálogos, leer §9 del documento de diseño.
- **Notas del entorno:**
  - **GitHub (07/12/2026):** repositorio privado https://github.com/moutinho25/Operacao_Degelo, rama `main`. Colaborador invitado: V1323. Instrucciones para el grupo en `README.md`. `.gitignore` de Unity en la raíz (excluye `Library`, `Temp`, `Logs`, `UserSettings`, `.csproj`/`.slnx`). Escenas y prefabs: una persona cada vez (git no los mezcla bien).
  - En la raíz del proyecto hay una **carpeta vacía** llamada `CLAUDE.md`. Este archivo vive en `.claude/CLAUDE.md` por eso.
  - VS Code está configurado en `.vscode/settings.json`, que excluye `Library` y usa `Operacao_Degelo.slnx`. En Unity hay que elegir VS Code como External Script Editor.
- **Limpieza del código (13/12/2026)** → detalle en [historial.md](historial.md)
- **Pingüinos dentro de la mochila (13/12/2026)** → detalle en [historial.md](historial.md)
- **Barra de resistencia por capacidad (13/12/2026)** → detalle en [historial.md](historial.md)
- **Agarre de bordes saltando con atracción (13/12/2026)** → detalle en [historial.md](historial.md)
- **Teclas colgado del borde (13/12/2026)** → detalle en [historial.md](historial.md)
- **Aviso de calor en pantalla (13/12/2026)** → detalle en [historial.md](historial.md)
- **Aviso de calor más gradual (13/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Transición de muerte (13/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Correcciones de plataformas 1, 2 y 8 (13/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Orden de carpetas (13/12, a petición del usuario)** → detalle en [historial.md](historial.md)
- **Suelos de las hitboxes aplanados (13/12, a petición del usuario: "varios puntos en diferentes niveles … se buguee el personaje")** → detalle en [historial.md](historial.md)
- **Fondo de arriba en espejo (13/12, a petición del usuario: "agarra el fondo de arriba, aplícale un espejo y ponlo abajo")** → detalle en [historial.md](historial.md)
- **Pieza 11 del Nivel 1 (13/12, a petición del usuario):** entregó `11.png`, `12.png` (4096×4096) y `Referencia  8 9 10 11.png` (4096×4096; 11 y referencia ahora en `_entregas_usadas/Nivel 1 piezas 11-12`). 11.png tiene el mismo lienzo que la referencia (98,6 % de píxeles iguales); en la referencia 7c está a escala 1 en (764, −20) y 8c a ~1,002 en (1454, 630). En la escena la 8 no coincide del todo con la referencia (~1 unidad y ~4 % de escala), así que la 11 se coloca respecto a la **7_1** (su techo se junta con la esquina de arriba de la 11): 11_0 en (3,597; −39,889) local de `Arte Escenario 3`, escala 1,0002, orden −5. **Degelo → Colocar pieza 11 del Nivel 1** (`Editor/LevelPiece11Setup.cs`): importa (Single, 100 PPU, centro, 4096, CompressedHQ, Clamp), crea 11_0 si no existe y rehace sus `Hitboxes`: pared sólida sin carámbanos y "Pinchos repisa gris" (la repisa gris está cubierta de pinchos: trigger + SpikeHazard; no hay suelo pisable). Las formas también están en `LevelHitboxSetup.Shapes`. `11.png` en Assets con el difuminado de cortes (original en OriginalesSinSuavizar). 12.png no salía en la referencia; ver la pieza 12.
- **Pieza 12 del Nivel 1 (13/12):** el usuario marcó la zona en una captura (debajo de la 8 y la 9, rellenando el hueco gris de abajo). 12.png = dos columnas unidas por una base de roca con un foso de pinchos. Por píxeles, su columna izquierda es el pie de la 8 redibujado (r 0,71, escala ~1) y la derecha el de la 9 (r 0,85, escala ~0,98); en la escena la 8 y la 9 están a otra distancia que en el dibujo, así que va a medio camino: 12_0 en (11,212; −67,172) local de `Arte Escenario 3`, escala 1,0587, **orden −3 (delante de la 8 y la 9, tapa sus pies)**. **Degelo → Colocar pieza 12 del Nivel 1** (`Editor/LevelPiece12Setup.cs`, mismo esquema que la 11): hitboxes "Columnas y base" (sólida; suelo del foso plano, repisa de la columna derecha plana) y "Pinchos del foso" (trigger + SpikeHazard). Formas también en `LevelHitboxSetup.Shapes`. Entrega movida a `_entregas_usadas/Nivel 1 piezas 11-12`; original sin difuminar en OriginalesSinSuavizar.
- **Zona de reaparición (13/12):** el usuario puso un cuadrado gris debajo de la 12 (sin guardar en la escena cuando se hizo esto) y pidió que fuera zona de reaparición. **Degelo → Convertir el cuadrado gris en zona de reaparición** (`Editor/RespawnZoneSetup.cs`): usa el objeto seleccionado (o uno llamado Square/Cuadrado sin scripts si solo hay uno), le pone BoxCollider2D trigger + `Checkpoint` (mismo sistema que `_Prefabs/Checkpoint`: guarda el respawn, restaura el calor, gris inactivo / azul activo) y un hijo "Punto de reaparición" en el centro de su borde de abajo como `spawnPoint`. No borra ni redimensiona el cuadrado; lo renombra a "Zona de reaparición".
- **Dibujo de la zona de reaparición (13/12):** el usuario entregó `ZONA DE REAPARICION NIVEL 2.png` (4096², repisa con tienda, tendedero, aguja de hielo y pico; entrega en `_entregas_usadas/Zona de reaparicion`, en Assets con difuminado de cortes, original en OriginalesSinSuavizar). El mismo menú **Degelo → Convertir el cuadrado gris en zona de reaparición** ahora también: desactiva el SpriteRenderer gris del cuadrado (sigue siendo trigger + Checkpoint; ya no se ve el cambio gris/azul), crea "Zona de reaparición (dibujo)" en `Arte Escenario 3` (100 PPU, escala 1, orden −3) con el suelo de la repisa (local 2,52; 2,88 = px 2300, 1760) en el borde de abajo del cuadrado, y su hitbox "Repisa" sólida (Merge) con suelo plano; tienda/pico/aguja sin colisión. Si el dibujo ya existe no lo mueve, solo rehace la hitbox. Punto de reaparición en el suelo, centro del cuadrado.
- **Niveles separados (13/12, a petición del usuario):** el Nivel 1 termina bajando por el pozo entre la 11 y la columna de la 8 ("CORTE"); el Nivel 2 empieza al final de ese pozo y cae a la repisa de la zona de reaparición (checkpoint del Cientista Louco). **Degelo → Separar Nivel 1 y Nivel 2** (`Editor/LevelSplitSetup.cs`): guarda y renombra `TestMovimiento.unity` → `_Scenes/Nivel1.unity` (MoveAsset, mismo GUID), crea `_Scenes/Nivel2.unity` como copia (si no existe), en Nivel1 desactiva "Zona de reaparición" y su dibujo y pone "Salida al Nivel 2" (trigger + `LevelExit`, local (−4,2; −38) de Arte Escenario 3, 4,6×3,6 local); en Nivel2 desactiva 1_0..5_0 y 7_1 y los PenguinPickup/Checkpoint/NPC por encima de la entrada, desactiva la salida y pone al Jugador, la cámara y "Entrada del Nivel 2" en local (−4,2; −55); Build Settings = Nivel1, Nivel2 (las demás desactivadas). Nada se borra. Runtime: `Level/LevelExit.cs` (ajustes en el Inspector: escena siguiente, tiempos, velocidad, desenfoque, negro) y `Level/LevelTransition.cs` (DontDestroyOnLoad: guarda mochila (`Backpack.RestoreFrom`/`NextId`, nuevos) y rasgos, congela al jugador, baja la cámara acelerando con desenfoque vertical (copias RawImage desplazadas de una RenderTexture), funde a negro, carga async, baja la cámara desde `arriveDistance` hasta el jugador quitando negro y desenfoque, descongela y `ResetFall`). Calor/estamina: llenos en el nivel nuevo. **Ojo:** la escena ya no se llama TestMovimiento. El Cientista Louco (NPC/diálogo) aún no existe.
- **Corte al empezar a bajar el pozo (13/12, corrección del usuario):** el corte no saltaba (la salida estaba más abajo, a mitad del pozo, y solo con OnTriggerEnter). Ahora: `PlayerController.AutoSlideDirection`/`AutoSlideSpeed` (nuevo: sin entrada; se pega a la pared de ese lado y desliza en WallSlide a velocidad fija, sin estamina; sin pared, se acerca a ella cayendo). `LevelExit` salta con OnTriggerStay al estar dentro bajando (no en suelo, vy ≤ 0,1); ajustes nuevos `slideSide`/`nextSlideSide` (1 = derecha, la columna), `slideSpeed` 4, `slideBeforeDrop` 0,5 s. `LevelTransition`: auto-deslizamiento → 0,5 s con la cámara siguiendo → cámara baja sola con desenfoque → negro → carga → en el Nivel 2 aparece deslizando (auto) y la cámara llega desde arriba siguiéndolo → al tocar suelo devuelve el control (máx. 8 s); `ResetFall` todo el rato. **Degelo → Ajustar salida del Nivel 1 y entrada del Nivel 2** (`Editor/LevelLinkAdjust.cs`): abre las dos escenas, salida en local (−5,3; −32,5) tamaño 6,6×5 (entrada del pozo); entrada/Jugador/cámara del Nivel 2 en local (−3,6; −58), junto a la columna; guarda ambas y Build Settings = Nivel1, Nivel2. `LevelSplitSetup` usa las mismas posiciones.

- **Paso Nivel 1 → Nivel 2 (13/12):** `LevelExit` detecta al jugador comparando rectángulos en FixedUpdate (no OnTrigger), si cae o desliza dentro; `LevelTransition` limpia lo estático al dar a Play (dominio sin recarga). Posiciones en `LevelLinkAdjust` (salida local (-4,55; -31) 5,9×6; entrada (-3,6; -54)). Durante la bajada automática no se gasta estamina.
- **Zona de caída segura (13/12):** el usuario murió al caer por un hueco junto a la primera plataforma del Nivel 1 ("el nivel es para abajo"). Causa: en Nivel1 `PlayerRespawn.fatalFallHeight` = **5** (el código trae 12; ese 5 está en la escena, no lo he tocado). Nuevo `Level/SafeFallZone.cs` (trigger: mientras el jugador está dentro, `ResetFall` cada frame; se dibuja verde en la escena) y menú **Degelo → Crear zona de caída segura** (`Editor/SafeFallZoneSetup.cs`, la crea en el centro de la vista Scene, 3×10, para colocarla y estirarla a mano). Alternativa global: subir Fatal Fall Height en el Jugador.
- **Hueco a la izquierda de la repisa del Nivel 2 (13/12, comprobado en Play con computer use):** dos cosas mataban al caer por el hueco entre "PlataformaAlta (1)" (forma gris) y la repisa de la zona de reaparición: (1) "ZonaMuerte (1)" (prefab ZonaMuerte, hijo de "Nivel 1", con el SpriteRenderer apagado = invisible pero matando) justo ahí → desactivada en Nivel1 y Nivel2 con **Degelo → Quitar la zona de muerte invisible del hueco** (`Editor/HiddenDeathZoneFix.cs`); (2) caída de 16,4 con Fatal Fall Height = 5 → **Degelo → Poner caída segura en el hueco del Nivel 2** (`Editor/GapSafeFallSetup.cs`): "Zona de caída segura" (SafeFallZone) en (−9; 28), 4,4×32, escena guardada. Probado: se descuelga de la repisa, cae y aterriza vivo. Fatal Fall Height sigue en 5.
- **Muerte por pinchos (13/12, probado en Play con computer use):** `Assets/_Sprites/Pinguim/MuertePinchos_1..10.png` = los 10 dibujos de "muerte por picos" (2880×1800) reducidos a la mitad (1440×900, mismo lienzo en todos), orden por número de archivo: se hincha (1-5), revienta (6-8), humo (9-10). Entrega en `_entregas_usadas\muerte por picos`. Código: `DeathCause.Spikes` (SpikeHazard llama `Die(DeathCause.Spikes)`), `PlayerAnimator.spikeDeathFrames`/`spikeDeathFps` (12) y `DeathAnimationDuration(cause)`; PlayerRespawn espera esa duración durante el zoom y luego el reloj (igual que la caída). Importación: en **Montar sprites del pingüino** (tamaño por área visible del fotograma 1, pivote en sus pies) y menú propio **Degelo → Montar muerte por pinchos del pingüino** (solo pone esos sprites, no toca Visual ni el resto). Aplicado y guardado en Nivel1 y Nivel2.

- **Rampas (14/12):** en suelo inclinado entre `slopeMinAngle` (30°) y `slopeMaxAngle` (70°) el pingüino se desliza cuesta abajo sin control (puede saltar); sigue en estado Idle (sin sprite propio). `PlayerController.OnSteepSlope`.
- **Plataformas que se caen (14/12):** `Level/FallingPlatform.cs` (jugador encima → tiembla 0,6 s → cae → desaparece → vuelve a los 3 s o al morir). Menú **Degelo → Crear plataforma que se cae** (capa Escenario, sprite `_Sprites/Greybox/Blanco.png`).
- **Cubo de aterrizaje seguro (14/12):** `Level/SafeLanding.cs`: caer encima no mata ni hace temblar (ResetFall al tocarlo + comprobación en `PlayerRespawn.OnSafeLanding`). Menú **Degelo → Crear cubo de aterrizaje seguro**. Plataformas que se caen: sin temblor (`fallDelay`) y sin poder colgarse de sus bordes (`PlayerController.NoGrab`).
- **Agarre de bordes más suave (14/12):** `ledgeReachAbove`→`ledgeGrabAbove` 0,45 y `ledgeMagnetDistance`→`ledgeGrabDistance` 0,45 (renombrados para que no manden los valores de las escenas). Plataformas que se caen: `waitBeforeFall` 1,2 s.- **Nivel 1 sin infiltrados (15/12):** `InfiltratorRules.scenesWithoutInfiltrators` (por defecto "Nivel1"): ahí todo rescatado es sano.
- **Especie al azar con hueco (15/12):** `PenguinPickup` con Random Species cambia al rescatar a una especie que quepa; solo no se coge si la mochila está llena.
- **Pausa (15/12):** `UI/PauseMenu.cs` se crea solo (Esc/P/Start): pantalla congelada con blur ligero y tinte azul, escarcha `Resources/Pausa/Hielo_1..8`, letras `Resources/Pausa/Letras`, botones provisionales Continuar/Opções/Sair do jogo.
- **Muerte por calor (15/12):** `DeathCause.Heat`; fotogramas `_Sprites/Pinguim/MuerteCalor_1..24` con el menú Degelo → Montar muerte por calor del pingüino.
- **Pausa más lenta + salida (15/12):** escarcha 0,9 s; al continuar, PAUSA sube/crece/se desvanece y la escarcha se retira (`exitTime` 0,5 s).
- **Pausa con un solo sprite (15/12):** `Resources/Pausa/Escarcha.png` (antes Hielo_8) con zoom out (`iceStartScale` 1,8 → 1); fondo nítido→desenfocado con fundido; blur sin pixelar (reduce y amplía por pasos).
- **Guardar pingüino (15/12):** `PlayerAnimator.rescueFrames` (`_Sprites/Pinguim/GuardarPinguino_1..14`, 14 fps) al rescatar en el suelo; bloquea el movimiento mientras dura. Menú Degelo → Montar muerte por calor y guardar pingüino (pone también `heatDeathFrames`).
- **Rescate con botón (15/12):** E / botón oeste del mando junto al pingüino (solo en el suelo). `PlayerController.PlaceForAction` lo pone a `rescueStandDistance` (0,8) mirándolo; el pingüino se oculta en `rescueHideFrame` (8); `rescueFramesPerSecond` 8 (antes rescueFps).
- **Aviso [E] Apanhar (15/12):** `PenguinPickup` muestra un TextMeshPro encima del pingüino con el jugador cerca (`hintText`, `hintHeight`, `hintFontSize`).
- **Menú principal (15/12):** `MainMenuStartup` al abrir el juego carga escena+checkpoint guardados (`SaveGame`, PlayerPrefs; lo escribe `Checkpoint`) y abre `PauseMenu.OpenMainMenu` (título texto + Continuar/Novo jogo/Opções/Sair). Editor: Degelo → Menú principal al dar a Play / Borrar partida guardada. Solo guarda posición (no mochila ni rasgos).
- **Guardado completo (15/12):** `SaveGame` (JSON en PlayerPrefs `degelo_save`) guarda al tocar checkpoint: escena+checkpoint, mochila (PenguinData), nextId, rasgos, pingüinos rescatados (`PenguinPickup.SaveKey` escena@posición) y checkpoints visitados. `SaveGame.Apply` lo restaura al abrir.
- **Efectos mudos arreglados (15/12):** la fuente `sfxSrc` de `GameAudio` estaba a volumen 0 (PlayOneShot multiplica por él); el salto suena con `PlayerController.OnJumped`.
- **Opções (15/12):** `OptionsPanel` (pausa y menú principal): barras Música/Sons, parar música y lista de controles (`Controls`, a mano); valores en `SoundOptions` (PlayerPrefs), los aplica `GameAudio`. La mochila no se abre con el menú (`PauseMenu.AnyOpen`).
- **Vídeo de introducción (15/12):** `IntroVideo`: primer vídeo de `Assets/StreamingAssets`, la primera vez que se juega, con botón Saltar vídeo; con su propio sonido (`WithSound = true`, volumen de Sons) desde el 17/12. Con cada vídeo nuevo, cambiar `SeenKey`.
- **Músicas (15/12):** vídeo inicial = `inicio antes de caer al hueco` (`GameAudio.introMusic`); Nivel1 y Nivel2 = `nivel 1 soundtrack fondo`; checkpoints = `Dialogos con el cientifico`. Las asigna Degelo → Montar sonido del juego.
- **Guardar pingüino más rápido (15/12):** `rescueAnimFps` = 10 (antes `rescueFramesPerSecond` 8).
- **Sonidos de la pausa (15/12):** `Resources/Pausa/PonerPausa` (con fade out, `pauseSoundFadeOut` 1,2 s) y `QuitarPausa`; los reproduce `PauseMenu`.
- **Sonidos de pausa sin retraso (15/12):** `PauseMenu` se salta el silencio inicial de los archivos; ajuste extra para quitar: `pauseOffSkip`.
- **Sonidos de muerte y salto (15/12):** `Resources/Muertes/MuertePinchos` (suena en el fotograma `spikeExplosionFrame` 6) y `MuerteCaida` (sustituye al aterrizaje); `Saltar.mp3` cambiado (el anterior en `_antiguo`). Falta sonido de muerte por calor.
- **Sonido de caída ajustable (15/12):** `GameAudio.fallDeathFrame` (1 = al estrellarse).
- **Nivel 1 → Nivel 2 automático (15/12):** `Editor/LevelSettingsSync`: al guardar Nivel1, lo que haya CAMBIADO en Jugador, cámara, Sonido e interfaz pasa a Nivel2 (no el escenario ni `PerLevel`: límites de cámara, música del nivel). Menús Degelo para apagarlo o copiarlo todo.
- **Salto (15/12):** `Saltar.mp3` = entrega `AUDIOS/SALTO NUEVO.mp3` (0,37 s).
- **Sonido al agarrarse a una esquina (15/12):** `GameAudio.ledgeGrab` (vacío = el del salto), al entrar en LedgeHang.
- **Pasos (15/12):** `Resources/Pasos/Paso_1..4` en orden, uno por pisada (`PlayerAnimator.footstepFrames` 3 y 6 → `OnFootstep`); sustituyen al bucle de andar. Volumen `GameAudio.footstepVolume`.
- **Deslizar (15/12):** `Deslizar.mp3` = `AUDIOS/DESLIZAR NUEVO.mp3` (7,9 s; el anterior en `_antiguo`); empieza desde el principio en cada deslizamiento.
- **Quejidos de salto (15/12):** `Resources/Quejidos/Salto_1..3`, uno al azar por salto sin repetir el anterior, junto al sonido de salto (`GameAudio.jumpVoiceVolume`).
- **Sonido de muerte por calor (16/12):** `Resources/Muertes/MuerteCalor`; `GameAudio.heatDeathFrame` (1) y `heatDeathVolume`.
- **Menú sobre el vídeo (16/12):** la primera vez, el fondo del menú principal es el primer fotograma del vídeo (`IntroVideo.Create` en `MainMenuStartup`, sin blur ni escarcha) y Jogar lo pone en marcha (`Begin`). Ya visto, el fondo vuelve a ser el último checkpoint.

- **Ambiente de cueva (16/12):** `Resources/Ambiente/Caverna.wav` (3 min en bucle sin corte, sacados del audio de 10 h de `AUDIOS` y con el volumen subido), bajo la música en los dos niveles; `GameAudio.ambienceVolume` (0.5), slider Sons. No meter los originales de 582 MB en `Assets`.
- **Menú en silencio y música al 10 % (16/12):** `MainMenuStartup` deja `AudioListener.volume` a 0 hasta pulsar algo del menú; música por defecto 10 % (`SoundOptions.DefaultMusic`); fondo del menú = segundo fotograma del vídeo (`IntroVideo.HoldFrame`).
- **Pantalla de inicio (16/12), sustituye al menú sobre el vídeo:** solo la primera vez, `StartScreen` (vídeo parado en el segundo 1, nieve `SnowOverlay`, escarcha, título, "Prima qualquer tecla para começar") → vídeo desde el segundo 1 (`IntroVideo.StartTime`) → menú principal normal. Todo lo encadena `MainMenuStartup`.
- **Cámara (16/12):** `CameraFollow.viewBelowFraction` baja ahora hasta 0.1 (antes mínimo 0.5), para poder ver más por arriba del jugador.
- **Ambiente del Nivel 2 (16/12):** `Resources/Ambiente/Nivel2.wav` (3 min en bucle de `SONIDO DE FONDO NIVEL 2 (2)`). `GameAudio` busca `Ambiente/<nombre de la escena>` y, si no hay, `Caverna`.
- **Campo `ambience` → `GameAudio.ambienceClip` (16/12):** renombrado para soltar el audio de la cueva que estaba asignado a mano en Nivel2. Vacío = el de cada nivel.
- **Uniones del Nivel 2 (16/12):** `N2_2..N2_10` con los cortes rectos (>= 150 px) difuminados 48 px, igual que el Nivel 1 pero hecho fuera de Unity; originales en `OriginalesSinSuavizar/_Sprites/NIVEL 2/CAPA JUGABLE`. Si se cambia una pieza hay que volver a difuminarla (y renovar su copia).
- **Degelo → Ajustar bordes del Nivel 2 (16/12):** `Editor/Nivel2EdgeWindow`: ancho del desvanecimiento y lados por pieza, partiendo del original; ajustes en `OriginalesSinSuavizar/bordes_nivel2.json`. Reconoce los dibujos nuevos y renueva su original.
- **Plataformas que se caen con arte (16/12):** `Editor/FallingPlatformArt` (menú Degelo -> Poner arte..., solo Nivel2): grande = L1..L5, pequeña = L1..L4 en el hijo `Trozos`; `FallingPlatform` tiembla (solo el dibujo) y se rompe en trozos. Tres paredes de hielo sólidas donde la referencia del Nivel 2.
- **Zona de reaparición recoloreada (16/12):** PNG sustituido en la misma ruta (nueva + parte baja de `1.png`, recortada en y=3125); hitbox `Repisa` hasta `RespawnZoneSetup.BottomY`. La vieja en `_antiguo\Zona de reaparicion hasta 16-12`.
- **Degelo -> Poner la plataforma inicial del Nivel 2 (16/12):** recrea `Zona de reaparición (dibujo)` (se había borrado de la escena) en el sitio de `Arte Nivel 2`, orden -13, con la hitbox `Repisa` (`RespawnZoneSetup`).
- **Plataformas que se caen más rápidas (16/12, tres veces):** `FallingPlatform.holdSeconds` 0,5 (al principio 1,2; 0,3 era demasiado poco), `dropGravity` 70 (30), `dropMaxSpeed` 34 (20), `releaseSpread` 0,1 (0,25); renombrados cada vez para que no manden los valores de la escena.
- **N2_8 partida en dos (16/12):** `N2_8_izq` y `N2_8_der` (corte vertical en x=1700 px, sin difuminar esa línea); menú Degelo -> Partir N2_8 (`Editor/SplitPiece8`), que corta también las hitboxes. Ojo: Montar escenario del Nivel 2 la vuelve a poner entera.
- **N2_7 partida en dos (16/12):** `N2_7_izq` y `N2_7_der`, corte vertical por la mitad; menú Degelo -> Partir N2_7 (mismo `SplitPiece8`).
- **Columna suelta del Nivel 2 (16/12):** `N2_columna` (= columna derecha de la N2_8); menú Degelo -> Añadir columna del Nivel 2 (`Editor/Nivel2Column`).
- **Límites de cámara (16/12):** `Camera/CameraLimits` (rectángulo con tiradores en la escena; varios = por zonas, manda el que contiene al jugador); menú Degelo -> Crear límites de cámara. Si hay alguno, `CameraFollow` ignora sus límites laterales.
- (16/12) Doble salto: tras saltar no cuenta como suelo 0,12 s y solo se salta apoyado o en coyote (PlayerController). Resistencia: con el primer pingüino del Nivel1 sale solo el anillo verde en el centro con blur (StaminaBar.CenterRing, una vez por partida; desde el 17/12 sin clave guardada: al empezar de cero vuelve a salir); al cargar partida no hay animación (Backpack.Restoring).
- **Fondos del Nivel 2 con parallax (16/12):** menú Degelo → Montar fondos con parallax del Nivel 2 (`Nivel2Backgrounds`; sustituye a `Nivel2FondoSetup`, no usar ese). Fondo unido y difuminado en `NIVEL 2/FONDO/Unido` (parallax 0,15) + `Fondo2` = el mismo dibujo del Nivel 2 desenfocado, `Unido/FondoLejano_blur` (0,75; ya no se usa FONDO_blur del Nivel 1). Órdenes: piezas −19..−3, fondo −25, Fondo1 −33..−30, Fondo2 −40 (el menú los recoloca).
- **Luces mosquita (16/12):** `LightMotes` en el fondo del Nivel 1 (se crea solo; menú Degelo → Poner luces mosquita en el nivel para ajustarlo).
- **Nivel 2 limpio de restos del Nivel 1 (16/12):** menú Degelo → Limpiar restos del Nivel 1 en el Nivel 2 (`Nivel2Cleanup`): borra Fondo1, piezas 1–8 y 11, y lo suelto por encima de la entrada; se quedan 12_0 y 9_0 (techo de la reaparición).
- **Oscuridad y mosquitas del jugador (17/12):** `PlayerFireflies` (se crea solo en todos los niveles con jugador): mapa oscuro menos un círculo de luz alrededor de las mosquitas que siguen al pingüino. Órdenes: oscuridad 60, luces 61. Menú Degelo → Poner mosquitas del jugador en el nivel para ajustarlo.
- **Viñeta y partículas de acciones (17/12):** `ScreenVignette` (se crea sola, canvas −5; menú Degelo → Poner viñeta en el nivel). `PlayerParticles` suelta partículas en pisadas, saltos, aterrizajes, agarres, subir bordes y rescates (apartado Acciones).
- **Equilibrio en la esquina (17/12):** al llegar andando a un borde se para y se balancea (`PlayerController.Balancing`, estado Idle; puede saltar o volver); pulsando hacia el borde `balanceHoldTime` 0,6 s se cuelga. Ayuda al agarre en el aire reducida: `ledgeReachUp`/`ledgeReachSide` 0,3 (antes 0,45).
- **Dibujos por código (17/12):** `Resources/Pinguino/Equilibrio_1..5` y `Rampa_1..7` los carga `PlayerAnimator` solo (sin menú); en la rampa usa un dibujo aparte inclinado. `Resources/Helado/Helado_1..57`: `IceCreamMachine` (lo añade `Checkpoint`), cae en la máquina al pasar.
- **Profundidad (17/12):** `DepthEffects` (se crea solo; menú Degelo → Poner efectos de profundidad en el nivel): SIN rocas negras de delante (al usuario no le gustaron), niebla y rayos (−19), polvo (−14/1/59). Dibujos en `Resources/Profundidad`.
- **Barras negras (17/12):** `WallFade` (se crea solo) pone un degradado desde las `pared` negras hacia dentro, orden −1 (encima del resplandor del jugador, −2, para que la luz no lo borre). Balanceo: el pie se dibuja en `PlayerController.BalanceCorner`, inclinado `balanceTilt` 8°.
- **Audios de `AUDIOS/nuevos` (17/12):** en `GameAudioExtras.cs` (parte de `GameAudio`, mismo Inspector); archivos en `Resources/Sonidos` (`Largos` = streaming) y `Resources/Ambiente/Variaciones` (suena uno al azar cada 6-16 s; añadir más = copiarlos ahí). `MuerteCalor` sustituido (el anterior en `_antiguo`); al purgar, `Purga_1` + `Purga_2` en vez de `Rasgar pele`. `MochilaCerrar` suena con la X de la máquina de purga. `VientoCaida` (viento-de-ciada) suena al caer deprisa, no es ambiente.
- **Ambiente más tenue (17/12):** `GameAudio.backgroundVolume` 0,12 (antes `ambienceVolume` 0,5) y `variationLevel` 0,15.
- **Menú y pausa de piedra (17/12):** `Resources/Menu/<Jogar|Opcoes|Sair|Vacio>_<Normal|Encima|Pulsado>` (`PauseMenu.MakeStoneButton`); `Vacio` = piedra sin letras hecha a partir de SAIR, para "Novo jogo". Escarcha y letras PAUSA nuevas.
- **Máquina de purga (17/12):** `PenguinInspectionMachine.cs` la monta sola al elegir un pingüino (`Resources/Mochila/Maquina_*`), con los textos y botones de `Inspecao`. Fondo de la mochila = la de rayas (misma ruta, huecos iguales).
- **Carpetas de entregas (17/12):** lo nuevo se deja en `AUDIOS` y `SPRITES NUEVOS`; al usarlo se mueve a `_entregas_usadas/<tema>`. Lo que no se ha usado, en `_sin_usar`. Las rutas antiguas citadas arriba están ahora en `_entregas_usadas`.
- **NPC respirando (17/12):** `Resources/NpcRespirar/<Especie>_1..3` (normalizados), los carga `NpcPenguinAnimator` (`breatheFps`). Las carpetas Macaroni y Rock Hopper de la entrega venían cambiadas: se asignaron por dibujo.
- **Carteles teclado/mando (17/12):** `_Sprites/Tutorial/1..4` = teclado (nuevos); `ControlSigns` pone `Resources/Carteles/Comando_1..4` al usar el mando. El 5 (agarrar en la beira) sigue solo en teclado.
- **Un solo botón encendido en los menús (17/12):** `PauseMenu.UpdateSelection`: al mover el ratón se quita la selección; con flechas o mando se selecciona el primero. No volver a seleccionar siempre el primero al abrir.
- **Análisis por partes (17/12):** al elegir un pingüino, `PenguinInspectionMachine.cs` desenfoca la mochila y enseña el NPC en grande; se elige parte (ratón/flechas/mando) y la máquina la enseña en primer plano (`Resources/Analise/<Especie>_<Olhos|Respirar|Garras|Bracos>_n`; partes, textos y zonas en `bodyParts`). Ojos que se cierran en horizontal (`h`) = infiltrado, en vertical (`v`) = sano (confirmado por el usuario). Braços y Garras comparten el rasgo `Claws`. Carpetas Macaroni/Rock Hopper cruzadas: asignadas por el dibujo.
- **Prueba de análisis y purga:** F8 en Play o Degelo → Probar análisis y purga (`UI/InspectionTest.cs`): 7 pingüinos, 4 infiltrados al azar; al cerrar vuelve la mochila real. No sale en la build final.
- **Opções con dibujos (17/12):** `OptionsPanel` usa `Resources/Opcoes`; la tabla tiene 8 filas dibujadas. **Cientista:** `MessagePopup` enseña `Resources/Cientista` (él + globo) con el texto del checkpoint.
- **Diálogos del Cientista (17/12):** `UI/ScientistDialog.cs`, textos en `Resources/Dialogos/Cientista_1..4.txt` (una línea = una intervención). Van por orden de checkpoints nuevos, no por sitio; `Progress` se guarda en `SaveGame.dialogues`. 1 = da el análisis con todo bloqueado y sin purga; 2 = Olhos; 3 = Respiração; 4 = Garras/Braços. `Checkpoint.traitsToUnlock`/`onFirstVisit` solo si ya se dieron los 4. Música de los diálogos = la de la pausa.
- **HUD nuevo (17/12):** `UI/HudSkin.cs` cambia los dibujos al empezar (`Resources/Hud`), sin tocar la escena: en el editor se sigue viendo el viejo hasta dar a Play.
- **Música por nivel (17/12):** `Resources/Musica/<escena>` sustituye a `levelMusic`; `<escena>_Tensao` entra con calor < 35 % o contagio (`GameAudioExtras`).
- **Equilibrio en la esquina:** cuerpo en diagonal hacia la caída (`balanceLean` 50, `balanceFoot`, `balanceRock`), según el dibujo del usuario.
- **Primer diálogo = al aparecer (17/12):** el 1 sale al empezar partida en el Nivel 1 (tras vídeo y menú); el checkpoint del Nivel 1 da el 2 y los del Nivel 2 el 3 y el 4 (el último puesto no habla).
- **Contagio sin muerte (17/12):** con la estamina a 0 el jugador va al 30 % y no salta (`Contagion.weakenedSpeed`, `PlayerController.WeakenedSpeed`). La primera vez el cientista lo explica (`Dialogos/Cientista_Contagio.txt`).
- **Purgado recuperable (17/12):** el pingüino purgado reaparece sano donde se rescató, solo en el mismo nivel (`PenguinPickup.returnAfterPurge`).
- **Esquinas:** la primera pulsación balancea; soltar y volver a pulsar cuelga al momento (sin espera).
- **Ambiente del Nivel 2 (17/12):** ranas coquí; `Resources/Ambiente/Nivel2.wav` = 90 s del original de 10 h, con el final enlazado al principio. El anterior, en `_antiguo`. Descargado de internet: comprobar derechos antes de publicar.
- **Sangre al purgar (17/12):** `PenguinInspectionBlood.cs`: mancha solo la pantalla de la máquina (morada = impostor, roja = inocente; `Resources/Analise/Sangre_*`), sale el texto y se cierra sola a los `bloodSeconds` (3 s).
- **Barra de calor al revés (17/12):** se LLENA con el calor (`HeatBar.fillsUp`), roja y parpadeando al final; `HeatStamina` por dentro sigue bajando de 100 a 0.
- **Primer infiltrado (17/12):** ninguno hasta el 3.er puesto del cientista (el primero del Nivel 2, contando la aparición como 1); el primer pingüino rescatado después lo es seguro (`InfiltratorRules.infiltratorsFromCheckpoint`, `firstOneGuaranteed`).
- **Sonido de calor:** `heatAlarmVolume` 0,45, entra casi en silencio y crece.
- **Jugable con mando (17/12):** `UI/GameInput.cs` (`UsingGamepad` = lo último usado; esconde el ratón) decide los botones que enseñan carteles, avisos y diálogos: todo aviso nuevo debe tener versión de mando. Mochila: `UI/BackpackNavigation.cs` (analógico/cruceta/flechas, A analiza, B cierra). Menús: B vuelve. Opções: la barra elegida se enciende con < >. Cruceta también para andar.
- **Menús con ambiente (17/12):** `MenuAtmosphere` (neblina morada, ojos, motas, nieve) en pausa, menú principal y pantalla de inicio; título dibujado con destello (`MenuTitleShine`), botones con entrada y zoom (`MenuButtonMotion`); arte en `Resources/Menu` (Titulo, Comecar, Saltar_*, Neblina, Olhos).
- **Botones de PlayStation (17/12):** `PadIcons` (dibujos en `Resources/Comando/Botoes`; en textos `{X} {O} {Q} {T} {R1} {OPTIONS}` con `PadIcons.SetText`), solo con mando: triángulo bajo la mochila del HUD, cuadrado sobre los pingüinos, R1 cerca de pared y X agarrado (`PlayerPadPrompts`), y ayudas de mochila, análisis, diálogos, opciones, pausa y vídeo.
- **Pinchos del final del Nivel 2 (17/12):** Degelo → Poner pinchos del final del Nivel 2 (`Editor/Nivel2FinalSpikes.cs`): 7 grupos en paredes, columnas y techo, en el hijo "Pinchos del final" de cada pieza.
- **Profundidad y final de la demo (17/12):** `DepthScreen` (metros contando y puntitos bajando): 0 a -350 al empezar partida (`PauseMenu.StartGame`/`NewGame`) y -350 a -600 entre niveles (`LevelExit.depthFrom/depthTo`). `DemoEndScreen`: zona creada sola en el pozo a la derecha de la última columna del Nivel 2 (`LevelExit.endOfDemo`) → "FIM DA DEMO" → menú (`MainMenuStartup.ReturnToMenu`).
- **Siempre 16:9 (17/12):** `Camera/ForceAspect.cs` en la build (resolución 16:9 en pantalla completa en ventana, franjas negras) y `Editor/GameView16x9.cs` en la ventana Game al dar a Play.
- **Créditos (17/12):** `CreditsRoll` tras "Obrigado por jogares!"; textos en `Resources/Creditos/Creditos.txt`, fondo y fuentes entregados en la misma carpeta (ManoAlzada.ttf recodificada a Unicode).
