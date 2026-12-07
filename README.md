# Operação: Degelo

Side-scroller vertical 2D en Unity: Pátroclo Rigoberto, un pingüino emperador, desciende hacia el núcleo de la Tierra rescatando pingüinos (algunos son infiltrados alienígenas).

Proyecto del Mestrado em Design e Desenvolvimento de Jogos Digitais (UBI, 2026).

- **Documento de diseño (referencia oficial):** [Docs/diseno_operacao_degelo.md](Docs/diseno_operacao_degelo.md)
- **Resumen y estado del desarrollo:** [.claude/CLAUDE.md](.claude/CLAUDE.md)

## Primera vez: descargar y abrir el proyecto

1. Instalar [Git](https://git-scm.com/) y **Unity Hub** con la versión **Unity 6000.6.0f1** (con otra versión puede romperse).
2. Aceptar la invitación al repositorio que llega por correo.
3. Descargar el proyecto en la carpeta que quieras:
   ```
   git clone https://github.com/moutinho25/Operacao_Degelo.git
   ```
   La primera vez Git abre el navegador para iniciar sesión en GitHub.
4. En Unity Hub: **Add → Add project from disk** y elegir la carpeta `Operacao_Degelo`.
5. La primera apertura tarda varios minutos: Unity vuelve a crear la carpeta `Library` (no está en GitHub a propósito).
6. Escena de pruebas: `Assets/_Scenes/TestMovimiento`.

## Cada día: cómo trabajar sin pisarnos

1. **Antes de empezar**, bajar lo que han subido los demás (con Unity cerrado o sin cambios a medias):
   ```
   git pull
   ```
2. Trabajar en Unity y **guardar** (Ctrl+S en la escena).
3. **Al terminar**, subir los cambios:
   ```
   git add .
   git commit -m "Qué he hecho, en una frase"
   git push
   ```
   Si `git push` da error porque alguien subió algo antes, hacer `git pull` y después `git push` otra vez.

## Reglas del grupo

- **Una escena, una persona.** Git no sabe mezclar dos cambios en la misma escena (`.unity`) o prefab. Avisad por el grupo antes de tocar una escena, y no la toquéis a la vez.
- **Subid siempre los `.meta`.** Cada archivo de `Assets` tiene su `.meta`; sin él se rompen las referencias. `git add .` ya los incluye.
- **No borréis ni mováis archivos fuera de Unity:** hacedlo desde la ventana Project para que el `.meta` vaya con ellos.
- Textos del juego en **portugués de Portugal**; comentarios del código en español.
- No se suben (ya lo impide `.gitignore`): `Library`, `Temp`, `Logs`, `UserSettings`, `Build`, `.csproj`/`.slnx`.

## Controles

A/D o flechas: moverse · Espacio: saltar · Shift izquierdo (mantener): agarrarse a la pared · S / flecha abajo: mirar abajo · Tab o I: mochila. También funciona con mando.
