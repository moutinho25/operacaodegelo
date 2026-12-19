using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor (no va en el juego): monta los sprites de caminar, saltar, agarrarse y deslizarse por la pared y saltar desde ella del pingüino
// en el Jugador de la escena abierta con un solo clic.
// Menú: Degelo → Montar sprites del pingüino
public static class PlayerSpriteSetup
{
    const string Folder = "Assets/_Sprites/Pinguim";
    const int FrameCount = 7;

    // ---------- Caminar (Andar_1..7) ----------
    // Lienzo de 1920x1080. Medidas en píxeles, contando desde arriba a la izquierda.
    const float WalkPixelsPerUnit = 470f;  // alto del pingüino en píxeles = 1 unidad de Unity
    const float WalkPivotXPixels = 920f;   // centro del cuerpo
    const float WalkFeetYPixels = 785f;    // altura de los pies (igual en todos: el bamboleo es parte del dibujo)

    // ---------- Tamaño igual en todas las animaciones ----------
    // Cada animación está dibujada a una escala distinta. En vez de poner los píxeles por unidad a ojo,
    // se mide el área visible del pingüino (casi no cambia con la postura) en cada grupo de dibujos
    // y se compara con la de caminar: PPU = WalkPixelsPerUnit * raíz(área del grupo / área de caminar).

    // ---------- Salto (Salto_1..7) ----------
    // El dibujo ya sube y baja dentro del lienzo; como la física ya mueve al jugador,
    // los pies de cada fotograma se calculan solos y se ponen en la base del collider.
    const float JumpPivotXPixels = 880f;

    // Qué fotograma de salto va en cada momento (números de Salto_N)
    static readonly int[] JumpUpFrameNumbers = { 1, 2, 3, 4 };   // agacharse y estirarse
    const int ApexFrameNumber = 5;                                // en lo alto
    const int FallFrameNumber = 6;                                // cayendo
    const int LandFrameNumber = 7;                                // aterrizaje

    // ---------- Pared (Parede_1..7) ----------
    // Dibujados con la pared a la DERECHA (el piolet apunta hacia ella).
    // 1-3: agacharse en el suelo (no se usan: en el juego uno siempre se agarra desde el aire),
    // 4: impulso con el piolet, 5-7: colgado (ojos cerrados → abiertos). Se queda el último.
    static readonly int[] WallGrabFrameNumbers = { 4, 5, 6, 7 };
    // Píxel (desde la izquierda) donde el dibujo toca la pared (punta del piolet y pie)
    const float WallTouchXPixels = 1412f;
    // Separación extra entre el dibujo y la pared (unidades del mundo; negativo = se mete en la pared)
    const float WallGap = 0f;

    // ---------- Deslizarse por la pared (Deslizar_1..6) ----------
    // Misma escala y posición que Parede_7, pared a la DERECHA. Se repiten en bucle después del agarre.
    const int SlideFrameCount = 6;

    // ---------- Salto de pared (SaltoHorizontal_1..8) ----------
    // Dibujados mirando a la IZQUIERDA.
    // El dibujo se desplaza por el lienzo (de una pared a otra); como la física ya mueve al jugador,
    // el centro y los pies de cada fotograma se calculan solos.
    // 1-2: colgado de la pared derecha, 3: impulso, 4-5: vuelo, 6: llegando, 7-8: colgado de la pared izquierda.
    // En el juego se usan 3-6; los colgados (1, 2, 7, 8) no, porque la pared ya usa Parede_4..7.
    static readonly int[] WallJumpFrameNumbers = { 3, 4, 5, 6 };

    // ---------- Dormirse (Dormirse_1..16) y durmiendo (Dormido_1..14) ----------
    // Cada fotograma viene recortado con un lienzo de tamaño distinto, así que el pivote se calcula
    // en cada uno: altura de los pies y centro de los pies (filas de abajo del dibujo), con el mismo
    // desplazamiento que tiene el pivote de Andar_1 respecto a sus pies, para que no dé un salto al dormirse.
    const int FallAsleepFrameCount = 16;
    const int SleepFrameCount = 14;
    // Despertar_1..2: mismo dibujante y escala que los de dormir (mismo PPU), pivote también en los pies
    const int WakeUpFrameCount = 2;
    // Respirar_1..4 (13/12): recortes (700, 170, 1580×1550) de los originales 2880×1800 de "SPRITE RESPIRACION"
    const int BreatheFrameCount = 4;
    // AgarreBorde_1..8 (13/12): recortes (940, 430, 1100×1350) de los originales 2880×1800 de "agarre borde".
    // Pared a la IZQUIERDA del dibujo. 1–7 = agarrarse (una vez), 8 = colgado (quieto: no hay animación de colgado),
    // 8,7,6,5,4 = subir (lo pidió así el usuario el 13/12).
    const int LedgeFrameCount = 8;
    const int LedgeGrabFrameCount = 7;
    static readonly int[] LedgeClimbUpFrameNumbers = { 8, 7, 6, 5, 4 };
    const int LedgeStandingFrames = 4;           // 1–4 todavía de pie en el borde (pivote en los pies)
    const float LedgeGripXPixels = 250f;         // punta de la aleta que agarra el canto (en AgarreBorde_7)
    const float LedgeGripYPixels = 540f;

    // ---------- Muerte por caída (MuerteCaida_1..23) ----------
    // Lienzo recortado de 1420x1200 (el mismo recorte en todos: el dibujo no se mueve dentro).
    // Tamaño: área visible de los fotogramas 1-6 (pingüino entero) frente a la de caminar.
    // Pivote: los pies del fotograma 1, el mismo para todos (el charco de sangre puede quedar algo por debajo).
    const int FallDeathFrameCount = 23;
    const int FallDeathIntactFrames = 6;

    // ---------- Muerte por pinchos (MuertePinchos_1..10) ----------
    // (13/12) Originales 2880x1800 de "muerte por picos" reducidos a la mitad (1440x900, el mismo lienzo en todos:
    // el dibujo no se mueve dentro). Se hincha (1-5), revienta (6-8) y queda humo (9-10).
    // Tamaño: área visible del fotograma 1 (pingüino entero) frente a la de caminar. Pivote: los pies del 1, el mismo para todos.
    const int SpikeDeathMaxFrames = 10;

    // Parte de abajo del dibujo (fracción de su alto) que se usa para encontrar el centro de los pies
    const float FeetBandFraction = 0.08f;

    // Altura del pingüino respecto a la altura del collider (1 = igual de alto)
    const float HeightFactor = 1f;

    // Cuánto se hunde el dibujo por debajo de la base del collider (unidades del mundo),
    // para que los pies parezcan apoyados en el suelo y no flotando
    const float FeetSink = 0.08f;

    [MenuItem("Degelo/Montar sprites del pingüino")]
    private static void Setup()
    {
        // ---------- 0. Medir el tamaño de cada grupo de dibujos ----------
        string[] walkPaths = new string[FrameCount];
        string[] jumpPaths = new string[FrameCount];
        for (int i = 0; i < FrameCount; i++)
        {
            walkPaths[i] = $"{Folder}/Andar_{i + 1}.png";
            jumpPaths[i] = $"{Folder}/Salto_{i + 1}.png";
        }
        string[] wallPaths = new string[WallGrabFrameNumbers.Length];
        for (int i = 0; i < wallPaths.Length; i++)
            wallPaths[i] = $"{Folder}/Parede_{WallGrabFrameNumbers[i]}.png";
        string[] wallJumpPaths = new string[WallJumpFrameNumbers.Length];
        for (int i = 0; i < wallJumpPaths.Length; i++)
            wallJumpPaths[i] = $"{Folder}/SaltoHorizontal_{WallJumpFrameNumbers[i]}.png";

        float walkArea = AverageVisibleArea(walkPaths);
        float jumpArea = AverageVisibleArea(jumpPaths);
        float wallArea = AverageVisibleArea(wallPaths);
        float wallJumpArea = AverageVisibleArea(wallJumpPaths);
        if (walkArea <= 0f || jumpArea <= 0f || wallArea <= 0f || wallJumpArea <= 0f) return;

        float jumpPixelsPerUnit = WalkPixelsPerUnit * Mathf.Sqrt(jumpArea / walkArea);
        float wallPixelsPerUnit = WalkPixelsPerUnit * Mathf.Sqrt(wallArea / walkArea);
        float wallJumpPixelsPerUnit = WalkPixelsPerUnit * Mathf.Sqrt(wallJumpArea / walkArea);
        Debug.Log($"Sprites del pingüino — píxeles por unidad: caminar {WalkPixelsPerUnit:0}, salto {jumpPixelsPerUnit:0}, " +
                  $"pared {wallPixelsPerUnit:0}, salto de pared {wallJumpPixelsPerUnit:0}");

        // ---------- 1. Configurar la importación de las imágenes ----------
        Sprite[] walk = new Sprite[FrameCount];
        Sprite[] jump = new Sprite[FrameCount];
        for (int i = 0; i < FrameCount; i++)
        {
            walk[i] = ImportSprite($"{Folder}/Andar_{i + 1}.png", WalkPixelsPerUnit, WalkPivotXPixels, WalkFeetYPixels);
            if (walk[i] == null) return;

            string jumpPath = $"{Folder}/Salto_{i + 1}.png";
            float feetY = FindFeetY(jumpPath);
            if (feetY < 0f) return;
            jump[i] = ImportSprite(jumpPath, jumpPixelsPerUnit, JumpPivotXPixels, feetY);
            if (jump[i] == null) return;
        }

        // Distancia (píxeles de caminar) del pivote de Andar_1 al centro de sus pies. Los grupos con el pivote
        // calculado en los pies (dormir, respirar, borde, muerte) la usan a su escala para no dar saltos al cambiar.
        float walkPivotToFeet = WalkPivotXPixels - FindFeetCenterX(walkPaths[0]);

        // ---------- 2. Montar el Jugador ----------
        PlayerController controller = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (controller == null)
        {
            EditorUtility.DisplayDialog("Sprites del pingüino", "No hay ningún objeto con PlayerController en la escena abierta.", "OK");
            return;
        }

        GameObject player = controller.gameObject;
        Undo.RegisterFullObjectHierarchyUndo(player, "Montar sprites del pingüino");

        // Hijo "Visual": así el dibujo no se deforma con la Scale del Jugador (0.8 x 1)
        Transform visual = player.transform.Find("Visual");
        if (visual == null)
        {
            GameObject go = new GameObject("Visual");
            Undo.RegisterCreatedObjectUndo(go, "Crear Visual");
            go.transform.SetParent(player.transform, false);
            visual = go.transform;
        }

        SpriteRenderer visualRenderer = visual.GetComponent<SpriteRenderer>();
        if (visualRenderer == null)
            visualRenderer = Undo.AddComponent<SpriteRenderer>(visual.gameObject);

        // El cuadrado del greybox se quita del Jugador (se copian material y orden de dibujo)
        SpriteRenderer rootRenderer = player.GetComponent<SpriteRenderer>();
        if (rootRenderer != null)
        {
            visualRenderer.sharedMaterial = rootRenderer.sharedMaterial;
            visualRenderer.sortingLayerID = rootRenderer.sortingLayerID;
            visualRenderer.sortingOrder = rootRenderer.sortingOrder;
            Undo.DestroyObjectImmediate(rootRenderer);
        }

        visualRenderer.sprite = walk[0];
        visualRenderer.color = Color.white;

        // Tamaño y posición: pies en la base del collider, misma altura que el collider.
        // El pingüino de caminar mide 1 unidad (sus píxeles por unidad = su altura en píxeles).
        Vector3 parentScale = player.transform.localScale;
        float colliderHeight = 1f;
        Vector2 feetLocal = new Vector2(0f, -0.5f);
        BoxCollider2D box = player.GetComponent<BoxCollider2D>();
        if (box != null)
        {
            colliderHeight = box.size.y;
            feetLocal = new Vector2(box.offset.x, box.offset.y - box.size.y * 0.5f);
        }
        float k = colliderHeight * Mathf.Abs(parentScale.y) * HeightFactor;
        Vector3 targetScale = new Vector3(k / Mathf.Abs(parentScale.x), k / Mathf.Abs(parentScale.y), 1f);
        Vector3 targetPos = new Vector3(feetLocal.x, feetLocal.y - FeetSink / Mathf.Abs(parentScale.y), 0f);
        // Si el usuario ha movido o escalado "Visual" a mano, se le pregunta antes de recolocarlo (13/12)
        bool moved = (visual.localPosition - targetPos).magnitude > 0.01f || (visual.localScale - targetScale).magnitude > 0.01f;
        if (!moved || EditorUtility.DisplayDialog("Sprites del pingüino",
                $"El dibujo del pingüino (\"Visual\") no está en su sitio respecto a la hitbox:\n" +
                $"ahora Position ({visual.localPosition.x:0.###}, {visual.localPosition.y:0.###}), Scale ({visual.localScale.x:0.###}, {visual.localScale.y:0.###});\n" +
                $"le corresponde Position ({targetPos.x:0.###}, {targetPos.y:0.###}), Scale ({targetScale.x:0.###}, {targetScale.y:0.###}).\n\n" +
                "¿Lo recoloco? (Si lo has movido a propósito, pulsa \"Dejarlo como está\": entonces los pies y las manos " +
                "de las animaciones pueden no coincidir con la hitbox.)",
                "Recolocarlo", "Dejarlo como está"))
        {
            visual.localScale = targetScale;
            visual.localPosition = targetPos;
        }

        // ---------- 3. Sprites de pared ----------
        // El pivote se pone de forma que el borde del dibujo que toca la pared
        // quede justo en el borde del collider (al voltear, también vale para la pared izquierda)
        float colliderHalfWidth = 0.5f * Mathf.Abs(parentScale.x) * (box != null ? box.size.x : 1f);
        float wallPivotX = WallTouchXPixels - (colliderHalfWidth + WallGap) / k * wallPixelsPerUnit;
        Sprite[] wall = new Sprite[WallGrabFrameNumbers.Length];
        for (int i = 0; i < WallGrabFrameNumbers.Length; i++)
        {
            string wallPath = $"{Folder}/Parede_{WallGrabFrameNumbers[i]}.png";
            float feetY = FindFeetY(wallPath);
            if (feetY < 0f) return;
            wall[i] = ImportSprite(wallPath, wallPixelsPerUnit, wallPivotX, feetY);
            if (wall[i] == null) return;
        }

        // ---------- 3b. Sprites de deslizarse por la pared ----------
        // Están dibujados igual que Parede_7 (misma escala y el piolet en el mismo sitio), así que usan
        // su mismo tamaño y pivote. Los pies se fijan a la altura de los de Parede_7 (no fotograma a fotograma)
        // para que el pequeño movimiento del dibujo se vea y el paso del agarre al deslizamiento no dé saltos.
        float slideFeetY = FindFeetY($"{Folder}/Parede_{WallGrabFrameNumbers[WallGrabFrameNumbers.Length - 1]}.png");
        if (slideFeetY < 0f) return;
        Sprite[] slide = new Sprite[SlideFrameCount];
        for (int i = 0; i < SlideFrameCount; i++)
        {
            string slidePath = $"{Folder}/Deslizar_{i + 1}.png";
            if (!File.Exists(slidePath))
            {
                EditorUtility.DisplayDialog("Sprites del pingüino", $"No se encuentra {slidePath}.", "OK");
                return;
            }
            slide[i] = ImportSprite(slidePath, wallPixelsPerUnit, wallPivotX, slideFeetY);
            if (slide[i] == null) return;
        }

        // ---------- 4. Sprites del salto de pared ----------
        Sprite[] wallJump = new Sprite[WallJumpFrameNumbers.Length];
        for (int i = 0; i < WallJumpFrameNumbers.Length; i++)
        {
            string path = $"{Folder}/SaltoHorizontal_{WallJumpFrameNumbers[i]}.png";
            float feetY = FindFeetY(path);
            if (feetY < 0f) return;
            float centerX = FindCenterX(path);
            wallJump[i] = ImportSprite(path, wallJumpPixelsPerUnit, centerX, feetY);
            if (wallJump[i] == null) return;
        }

        // ---------- 5. Sprites de dormirse y durmiendo ----------
        Sprite[] fallAsleep = null, sleep = null, wakeUp = null;
        if (File.Exists($"{Folder}/Dormirse_1.png"))
        {
            string[] sleepPaths = new string[FallAsleepFrameCount + SleepFrameCount];
            for (int i = 0; i < FallAsleepFrameCount; i++) sleepPaths[i] = $"{Folder}/Dormirse_{i + 1}.png";
            for (int i = 0; i < SleepFrameCount; i++) sleepPaths[FallAsleepFrameCount + i] = $"{Folder}/Dormido_{i + 1}.png";

            float sleepArea = AverageVisibleArea(sleepPaths);
            if (sleepArea <= 0f) return;
            float sleepPixelsPerUnit = WalkPixelsPerUnit * Mathf.Sqrt(sleepArea / walkArea);
            Debug.Log($"Sprites del pingüino — píxeles por unidad de dormir: {sleepPixelsPerUnit:0}");

            float pivotOffset = walkPivotToFeet * sleepPixelsPerUnit / WalkPixelsPerUnit;

            Sprite[] all = new Sprite[sleepPaths.Length];
            for (int i = 0; i < sleepPaths.Length; i++)
            {
                float feetY = FindFeetY(sleepPaths[i]);
                if (feetY < 0f) return;
                float pivotX = FindFeetCenterX(sleepPaths[i]) + pivotOffset;
                all[i] = ImportSprite(sleepPaths[i], sleepPixelsPerUnit, pivotX, feetY);
                if (all[i] == null) return;
            }
            fallAsleep = new Sprite[FallAsleepFrameCount];
            sleep = new Sprite[SleepFrameCount];
            System.Array.Copy(all, 0, fallAsleep, 0, FallAsleepFrameCount);
            System.Array.Copy(all, FallAsleepFrameCount, sleep, 0, SleepFrameCount);

            if (File.Exists($"{Folder}/Despertar_1.png"))
            {
                wakeUp = new Sprite[WakeUpFrameCount];
                for (int i = 0; i < WakeUpFrameCount; i++)
                {
                    string path = $"{Folder}/Despertar_{i + 1}.png";
                    float feetY = FindFeetY(path);
                    if (feetY < 0f) return;
                    wakeUp[i] = ImportSprite(path, sleepPixelsPerUnit, FindFeetCenterX(path) + pivotOffset, feetY);
                    if (wakeUp[i] == null) return;
                }
            }
        }
        else
        {
            Debug.LogWarning($"No están los sprites de dormir ({Folder}/Dormirse_1.png): el pingüino no se dormirá.");
        }

        // ---------- 5b. Respirar (quieto): Respirar_1..4 ----------
        // Recortados todos con el mismo rectángulo del lienzo original, así que comparten pivote:
        // los pies se quedan quietos y solo se mueve el cuerpo. Escala medida como los demás grupos.
        Sprite[] breathe = null;
        if (File.Exists($"{Folder}/Respirar_1.png"))
        {
            string[] breathePaths = new string[BreatheFrameCount];
            for (int i = 0; i < BreatheFrameCount; i++) breathePaths[i] = $"{Folder}/Respirar_{i + 1}.png";
            float breatheArea = AverageVisibleArea(breathePaths);
            if (breatheArea <= 0f) return;
            float breathePixelsPerUnit = WalkPixelsPerUnit * Mathf.Sqrt(breatheArea / walkArea);
            Debug.Log($"Sprites del pingüino — píxeles por unidad de respirar: {breathePixelsPerUnit:0}");

            float breatheFeetY = FindFeetY(breathePaths[0]);
            if (breatheFeetY < 0f) return;
            float breathePivotX = FindFeetCenterX(breathePaths[0]) + walkPivotToFeet * breathePixelsPerUnit / WalkPixelsPerUnit;

            breathe = new Sprite[BreatheFrameCount];
            for (int i = 0; i < BreatheFrameCount; i++)
            {
                breathe[i] = ImportSprite(breathePaths[i], breathePixelsPerUnit, breathePivotX, breatheFeetY);
                if (breathe[i] == null) return;
            }
        }

        // ---------- 5c. Agarrarse al borde: AgarreBorde_1..8 ----------
        // 1–4: resbala en el borde (de pie) → pivote en los pies, como caminar.
        // 5–8: se gira y se cuelga → pivote calculado para que la punta de la aleta (LedgeGripPixels)
        // quede justo en el canto del borde cuando el PlayerController lo deja colgado.
        Sprite[] ledgeGrab = null, ledgeHang = null, ledgeClimbUp = null;
        if (File.Exists($"{Folder}/AgarreBorde_1.png"))
        {
            string[] standPaths = new string[LedgeStandingFrames];
            for (int i = 0; i < LedgeStandingFrames; i++) standPaths[i] = $"{Folder}/AgarreBorde_{i + 1}.png";
            float ledgeArea = AverageVisibleArea(standPaths);
            if (ledgeArea <= 0f) return;
            float ledgePixelsPerUnit = WalkPixelsPerUnit * Mathf.Sqrt(ledgeArea / walkArea);
            Debug.Log($"Sprites del pingüino — píxeles por unidad de agarrarse al borde: {ledgePixelsPerUnit:0}");

            float feetOffset = walkPivotToFeet * ledgePixelsPerUnit / WalkPixelsPerUnit;

            // Punto de agarre respecto al origen de "Visual" (pies del collider), en unidades del mundo:
            // la pared a la izquierda del dibujo, a medio collider (+ el hueco del controlador) del centro,
            // y el borde a (alto del collider − ledgeHangHeadAbove) por encima de los pies (+ FeetSink).
            float wallDistance = colliderHalfWidth + 0.02f;
            float gripHeight = k - controller.ledgeHangHeadAbove + FeetSink;
            float pxPerWorld = ledgePixelsPerUnit / k;
            float hangPivotX = LedgeGripXPixels + wallDistance * pxPerWorld;
            float hangPivotY = LedgeGripYPixels + gripHeight * pxPerWorld;   // desde arriba

            Sprite[] all = new Sprite[LedgeFrameCount];
            for (int i = 0; i < LedgeFrameCount; i++)
            {
                string path = $"{Folder}/AgarreBorde_{i + 1}.png";
                if (!File.Exists(path))
                {
                    EditorUtility.DisplayDialog("Sprites del pingüino", $"No se encuentra {path}.", "OK");
                    return;
                }
                if (i < LedgeStandingFrames)
                {
                    float feetY = FindFeetY(path);
                    if (feetY < 0f) return;
                    all[i] = ImportSprite(path, ledgePixelsPerUnit, FindFeetCenterX(path) + feetOffset, feetY);
                }
                else all[i] = ImportSprite(path, ledgePixelsPerUnit, hangPivotX, hangPivotY);
                if (all[i] == null) return;
            }
            ledgeGrab = new Sprite[LedgeGrabFrameCount];
            ledgeHang = new Sprite[LedgeFrameCount - LedgeGrabFrameCount];
            System.Array.Copy(all, 0, ledgeGrab, 0, ledgeGrab.Length);
            System.Array.Copy(all, LedgeGrabFrameCount, ledgeHang, 0, ledgeHang.Length);
            ledgeClimbUp = new Sprite[LedgeClimbUpFrameNumbers.Length];
            for (int i = 0; i < ledgeClimbUp.Length; i++) ledgeClimbUp[i] = all[LedgeClimbUpFrameNumbers[i] - 1];
        }

        // ---------- 6. Sprites de muerte por caída ----------
        Sprite[] fallDeath = null;
        if (File.Exists($"{Folder}/MuerteCaida_1.png"))
        {
            string[] intactPaths = new string[FallDeathIntactFrames];
            for (int i = 0; i < FallDeathIntactFrames; i++) intactPaths[i] = $"{Folder}/MuerteCaida_{i + 1}.png";
            float deathArea = AverageVisibleArea(intactPaths);
            if (deathArea <= 0f) return;
            float deathPixelsPerUnit = WalkPixelsPerUnit * Mathf.Sqrt(deathArea / walkArea);
            Debug.Log($"Sprites del pingüino — píxeles por unidad de la muerte por caída: {deathPixelsPerUnit:0}");

            string first = $"{Folder}/MuerteCaida_1.png";
            float deathFeetY = FindFeetY(first);
            if (deathFeetY < 0f) return;
            float deathPivotX = FindFeetCenterX(first) + walkPivotToFeet * deathPixelsPerUnit / WalkPixelsPerUnit;

            var list = new System.Collections.Generic.List<Sprite>();
            for (int i = 1; i <= FallDeathFrameCount; i++)
            {
                string path = $"{Folder}/MuerteCaida_{i}.png";
                if (!File.Exists(path)) break;
                Sprite s = ImportSprite(path, deathPixelsPerUnit, deathPivotX, deathFeetY);
                if (s == null) return;
                list.Add(s);
            }
            fallDeath = list.ToArray();
        }

        // ---------- 6b. Sprites de muerte por pinchos ----------
        Sprite[] spikeDeath = ImportSpikeDeath(walkArea, walkPivotToFeet);

        // Componente de animación
        PlayerAnimator animator = player.GetComponent<PlayerAnimator>();
        if (animator == null)
            animator = Undo.AddComponent<PlayerAnimator>(player);

        animator.spriteRenderer = visualRenderer;
        animator.walkFrames = walk;
        animator.idleSprite = walk[0];   // quieto sin dibujos de respirar = primer fotograma de caminar
        animator.idleFrames = breathe;   // respirar (orden 1,1,2,2,3,3,4,4,4,4,3,3,2,2,1,1 en idleSequence)
        animator.ledgeGrabFrames = ledgeGrab;
        animator.ledgeHangFrames = ledgeHang;
        animator.ledgeClimbUpFrames = ledgeClimbUp;

        animator.jumpUpFrames = new Sprite[JumpUpFrameNumbers.Length];
        for (int i = 0; i < JumpUpFrameNumbers.Length; i++)
            animator.jumpUpFrames[i] = jump[JumpUpFrameNumbers[i] - 1];
        animator.apexSprite = jump[ApexFrameNumber - 1];
        animator.fallSprite = jump[FallFrameNumber - 1];
        animator.landSprite = jump[LandFrameNumber - 1];
        animator.wallGrabFrames = wall;
        animator.wallSlideFrames = slide;
        animator.wallJumpFrames = wallJump;
        animator.wallJumpDrawnFacingLeft = true;
        animator.fallAsleepFrames = fallAsleep;
        animator.sleepFrames = sleep;
        animator.wakeUpFrames = wakeUp;
        animator.fallDeathFrames = fallDeath;
        animator.spikeDeathFrames = spikeDeath;

        // Los tamaños ya salen iguales al medirlos: los retoques vuelven a 1
        animator.jumpScale = 1f;
        animator.wallGrabScale = 1f;
        animator.wallJumpScale = 1f;

        controller.colorByState = false;

        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(visual);
        EditorUtility.SetDirty(visualRenderer);
        EditorSceneManager.MarkSceneDirty(player.scene);

        Selection.activeGameObject = visual.gameObject;
        EditorUtility.DisplayDialog("Sprites del pingüino",
            "Hecho. Guarda la escena con Ctrl+S y dale a Play.", "OK");
    }

    // Importa MuertePinchos_1..N (null si no están)
    private static Sprite[] ImportSpikeDeath(float walkArea, float walkPivotToFeet)
        => ImportDeath("MuertePinchos", SpikeDeathMaxFrames, walkArea, walkPivotToFeet);

    // Importa {prefijo}_1..N midiendo el primer fotograma (el pingüino entero) para igualar su tamaño al de andar
    private static Sprite[] ImportDeath(string prefix, int maxFrames, float walkArea, float walkPivotToFeet)
    {
        string first = $"{Folder}/{prefix}_1.png";
        if (!File.Exists(first)) return null;
        float area = AverageVisibleArea(new[] { first });
        if (area <= 0f) return null;
        float ppu = WalkPixelsPerUnit * Mathf.Sqrt(area / walkArea);
        Debug.Log($"Sprites del pingüino — píxeles por unidad de {prefix}: {ppu:0}");
        float feetY = FindFeetY(first);
        if (feetY < 0f) return null;
        float pivotX = FindFeetCenterX(first) + walkPivotToFeet * ppu / WalkPixelsPerUnit;

        var list = new System.Collections.Generic.List<Sprite>();
        for (int i = 1; i <= maxFrames; i++)
        {
            string path = $"{Folder}/{prefix}_{i}.png";
            if (!File.Exists(path)) break;
            Sprite s = ImportSprite(path, ppu, pivotX, feetY);
            if (s == null) return null;
            list.Add(s);
        }
        return list.ToArray();
    }

    // Solo la muerte por pinchos: no toca el resto de animaciones ni la posición del dibujo (13/12)
    [MenuItem("Degelo/Montar muerte por pinchos del pingüino")]
    private static void SetupSpikeDeathOnly()
    {
        string[] walkPaths = new string[FrameCount];
        for (int i = 0; i < FrameCount; i++) walkPaths[i] = $"{Folder}/Andar_{i + 1}.png";
        float walkArea = AverageVisibleArea(walkPaths);
        if (walkArea <= 0f) return;
        float walkPivotToFeet = WalkPivotXPixels - FindFeetCenterX(walkPaths[0]);

        PlayerAnimator animator = Object.FindAnyObjectByType<PlayerAnimator>(FindObjectsInactive.Include);
        if (animator == null)
        {
            EditorUtility.DisplayDialog("Muerte por pinchos", "No hay ningún PlayerAnimator en la escena abierta.", "OK");
            return;
        }
        Sprite[] frames = ImportSpikeDeath(walkArea, walkPivotToFeet);
        if (frames == null || frames.Length == 0)
        {
            EditorUtility.DisplayDialog("Muerte por pinchos", $"No encuentro {Folder}/MuertePinchos_1.png.", "OK");
            return;
        }
        Undo.RecordObject(animator, "Muerte por pinchos");
        animator.spikeDeathFrames = frames;
        EditorUtility.SetDirty(animator);
        EditorSceneManager.MarkSceneDirty(animator.gameObject.scene);
        EditorUtility.DisplayDialog("Muerte por pinchos",
            $"Puestos {frames.Length} fotogramas de muerte por pinchos en el Jugador.\n\nGuarda la escena con Ctrl+S.", "OK");
    }

    // Muerte por calor: MuerteCalor_1..N (el 1 es el pingüino entero, sirve para medir el tamaño)
    [MenuItem("Degelo/Montar muerte por calor y guardar pingüino")]
    private static void SetupHeatDeathOnly()
    {
        string[] walkPaths = new string[FrameCount];
        for (int i = 0; i < FrameCount; i++) walkPaths[i] = $"{Folder}/Andar_{i + 1}.png";
        float walkArea = AverageVisibleArea(walkPaths);
        if (walkArea <= 0f) return;
        float walkPivotToFeet = WalkPivotXPixels - FindFeetCenterX(walkPaths[0]);

        PlayerAnimator animator = Object.FindAnyObjectByType<PlayerAnimator>(FindObjectsInactive.Include);
        if (animator == null)
        {
            EditorUtility.DisplayDialog("Muerte por calor", "No hay ningún PlayerAnimator en la escena abierta.", "OK");
            return;
        }
        Sprite[] frames = ImportDeath("MuerteCalor", 60, walkArea, walkPivotToFeet);
        if (frames == null || frames.Length == 0)
        {
            EditorUtility.DisplayDialog("Muerte por calor", $"No encuentro {Folder}/MuerteCalor_1.png.", "OK");
            return;
        }
        // Guardar pingüino en el saco: GuardarPinguino_1..N (el 1 es el pingüino sin saco)
        Sprite[] rescue = ImportDeath("GuardarPinguino", 60, walkArea, walkPivotToFeet);

        Undo.RecordObject(animator, "Muerte por calor y guardar pingüino");
        animator.heatDeathFrames = frames;
        if (rescue != null && rescue.Length > 0) animator.rescueFrames = rescue;
        EditorUtility.SetDirty(animator);
        EditorSceneManager.MarkSceneDirty(animator.gameObject.scene);
        EditorUtility.DisplayDialog("Muerte por calor y guardar pingüino",
            $"Puestos {frames.Length} fotogramas de muerte por calor y {(rescue != null ? rescue.Length : 0)} de guardar pingüino en el Jugador.\n\nGuarda la escena con Ctrl+S.", "OK");
    }

    // Configura una imagen como sprite con el pivote en (pivotX, feetY), en píxeles desde arriba a la izquierda
    private static Sprite ImportSprite(string path, float pixelsPerUnit, float pivotXPixels, float feetYPixels)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            EditorUtility.DisplayDialog("Sprites del pingüino", $"No se encuentra {path}.", "OK");
            return null;
        }

        importer.GetSourceTextureWidthAndHeight(out int width, out int height);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = new Vector2(pivotXPixels / width, (height - feetYPixels) / height);
        importer.SetTextureSettings(settings);

        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Centro horizontal del dibujo (media de los píxeles visibles; el piolet es fino y casi no lo mueve).
    // Devuelve píxeles desde la izquierda.
    private static float FindCenterX(string path)
    {
        Color32[] pixels = DegeloEditorUtils.ReadPixels(path, out int w, out int h);

        double sumX = 0;
        long count = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (pixels[y * w + x].a > 128)
                {
                    sumX += x;
                    count++;
                }

        return count > 0 ? (float)(sumX / count) : w * 0.5f;
    }

    // Centro horizontal de los pies: media de los píxeles visibles en la franja de abajo del dibujo
    // (FeetBandFraction de su alto). Devuelve píxeles desde la izquierda.
    private static float FindFeetCenterX(string path)
    {
        Color32[] pixels = DegeloEditorUtils.ReadPixels(path, out int w, out int h);

        // Filas visibles más baja y más alta (en Texture2D la fila 0 es la de abajo)
        int bottom = -1, top = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (pixels[y * w + x].a > 128)
                {
                    if (bottom < 0) bottom = y;
                    top = y;
                    break;
                }
        if (bottom < 0) return w * 0.5f;

        int bandTop = bottom + Mathf.Max(1, Mathf.RoundToInt((top - bottom) * FeetBandFraction));
        double sumX = 0;
        long count = 0;
        for (int y = bottom; y <= bandTop; y++)
            for (int x = 0; x < w; x++)
                if (pixels[y * w + x].a > 128)
                {
                    sumX += x;
                    count++;
                }
        return count > 0 ? (float)(sumX / count) : w * 0.5f;
    }

    // Media del número de píxeles visibles de varias imágenes (sirve para comparar a qué escala está dibujado cada grupo).
    // Devuelve -1 si falta alguna.
    private static float AverageVisibleArea(string[] paths)
    {
        double total = 0;
        foreach (string path in paths)
        {
            if (!File.Exists(path))
            {
                EditorUtility.DisplayDialog("Sprites del pingüino", $"No se encuentra {path}.", "OK");
                return -1f;
            }

            Color32[] pixels = DegeloEditorUtils.ReadPixels(path, out _, out _);

            long count = 0;
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].a > 128) count++;
            total += count;
        }
        return (float)(total / paths.Length);
    }

    // Busca la fila más baja con píxeles visibles (los pies). Devuelve píxeles desde arriba, o -1 si falla.
    private static float FindFeetY(string path)
    {
        if (!File.Exists(path))
        {
            EditorUtility.DisplayDialog("Sprites del pingüino", $"No se encuentra {path}.", "OK");
            return -1f;
        }

        Color32[] pixels = DegeloEditorUtils.ReadPixels(path, out int w, out int h);

        // En Texture2D la fila 0 es la de abajo
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (pixels[y * w + x].a > 128)
                    return h - y;

        return h;
    }
}
