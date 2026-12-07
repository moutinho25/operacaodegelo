# Pendiente en Unity: construir los niveles (decidido el 27/10/2026)

> El usuario construye los niveles de §11 ANTES del paso 7 (diálogos). Claude le guía una parte cada vez.

## ⏭️ 0. Probar el control en el aire (EMPEZAR AQUÍ)
Cambio de código del 27/10, sin probar todavía: `airControl` se ha sustituido por `airAcceleration` (por defecto 10).
1. Comprobar que la Console no tiene errores.
2. Play: saltar corriendo y pulsar la dirección contraria → debe girar poco a poco. Saltar sin pulsar nada → mantiene la dirección.
3. Probar la chimenea: ahora el salto de pared conserva el impulso. Si se pasa de largo, bajar Wall Jump Force X.
4. Ajustar Air Acceleration durante el Play (0 = sin control, 30+ = casi como antes), apuntar el valor que guste y ponerlo con el Play parado. Durante el Play, mejor no tener `Jugador` seleccionado, porque va a tirones.

## A. Prefabs (después de la parte 0)
Carpeta `Assets/_Prefabs`. Arrastrar desde `TestMovimiento`: `Pinguim`, `Checkpoint`, una plataforma (`Plataforma`) y una pared (`Pared`).
Sirven para cambiar más tarde los cuadrados por sprites en un solo sitio.

## B. Escena `GameScene`
Con `TestMovimiento` abierta: File → Save As → `Assets/_Scenes/GameScene`. Así se copian el `Jugador`, la cámara, el `Canvas` y todas sus conexiones.
En `GameScene`, borrar las plataformas y pingüinos de prueba. Conservar `Jugador`, `Main Camera`, `Canvas`, `EventSystem`, `Checkpoint` y `ZonaMuerte`.
Crear un objeto vacío por sección para ordenar: `Prologo`, `Nivel1`, `Nivel2`, `Nivel3`, `Final`.

## C. Construir (reglas para que funcione con las mecánicas)
- Se baja hacia Y negativa. El jugador empieza arriba (prólogo).
- No puede haber caídas de más de 12 unidades sin una pared donde frenar (`fatalFallHeight`).
- Chimeneas para el salto de pared: la misma anchura que la de `TestMovimiento`.
- El Calor baja más rápido cuanto más profundo (1/s + 0.02/s por unidad, con un tope de 5/s). Cada tramo entre checkpoints debe poder hacerse en unos 30–60 s.
- Checkpoint 1: Traits To Unlock = `Eyes`. Checkpoint 2 (duplicar con Ctrl+D para conservar el aviso): `Breathing` y otro texto en On First Visit.
- Nivel 1: 1 pingüino Adélia. Nivel 2: 2 pingüinos (uno `AlwaysInfiltrator`, para el aviso morado del guion).
- `ZonaMuerte` estirada debajo de todo el nivel y también en los abismos.
- Garras: sin decidir (las desbloquearía un tercer checkpoint o un informe en el Nivel 3).
