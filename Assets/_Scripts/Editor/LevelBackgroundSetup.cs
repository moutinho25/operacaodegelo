using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Coloca los dos fondos del Nivel 1 detrás de la capa jugable (piezas de "Arte Escenario 3"):
//   Fondo1 = "IZQUIERDA CAPA FONDO" + "DERECHA CAPA FONDO" (cuevas con huecos), parallax suave.
//            Son dos trozos de un mismo dibujo panorámico: la DERECHA es la IZQUIERDA desplazada 1729 px a la
//            izquierda y 14 px hacia arriba (comparado por píxeles: en la zona común son iguales). Juntos miden
//            5596 × 4110 px. Se usan las copias "_suave" (bordes rectos del lienzo difuminados con alfa y la
//            costura vertical de la IZQUIERDA en x 1014 suavizada); los originales no se tocan.
//   Fondo2 = "FONDO_blur" (copia desenfocada de "FONDO.png"), el más lejano, parallax fuerte.
// Los tres PNG tienen el mismo lienzo que la composición de referencia del nivel (3867 × 4096 px), así que
// se colocan donde encaja esa referencia. Para encontrarla se usa la pieza 2 de CAPA JUGABLE, que el usuario
// no ha escalado: en la referencia, el lienzo de la pieza 2 empieza en (-27, 1067) px desde arriba a la izquierda
// (medido comparando píxeles el 12/12). Si se mueve la pieza 2, basta con volver a pulsar el menú.
// El parallax lo hace ParallaxLayer (factor > 0 = fondo). El Fondo2 se agranda si hace falta para que la cámara
// no vea nunca su borde en todo el recorrido del nivel.
// Se puede repetir: borra los Fondo1/Fondo2 anteriores y los vuelve a crear.
// Menú: Degelo → Colocar fondos del Nivel 1
public static class LevelBackgroundSetup
{
    const string LevelFolder = "Assets/_Sprites/NIVEL 1";
    const string LeftPath = LevelFolder + "/IZQUIERDA CAPA FONDO_suave.png";
    const string RightPath = LevelFolder + "/DERECHA CAPA FONDO_suave.png";
    const string FarPath = LevelFolder + "/FONDO_blur.png";
    const string Piece2Path = LevelFolder + "/CAPA JUGABLE/2.png";
    const string RootName = "Arte Escenario 3";

    // Lienzo de la referencia (y de los fondos), en píxeles
    const float RefWidth = 3867f, RefHeight = 4096f;
    // Esquina de arriba a la izquierda del lienzo de la pieza 2 dentro de la referencia (píxeles, Y hacia abajo)
    static readonly Vector2 Piece2OffsetInRef = new Vector2(-27f, 1067f);
    // Si no se encuentra la pieza 2: centro de la referencia en coordenadas locales de "Arte Escenario 3"
    static readonly Vector2 FallbackLocalCenter = new Vector2(-0.22f, -6.5587f);

    const float BackgroundPixelsPerUnit = 100f;

    // Posición de cada trozo del Fondo1 respecto al centro de la panorámica (píxeles, Y hacia arriba).
    // Panorámica en coordenadas de la IZQUIERDA (Y hacia abajo): x 0..5596, y 0..4110, centro (2798, 2055).
    // Centro de la IZQUIERDA (1933.5, 2048) → (−864.5, +7); centro de la DERECHA (3662.5, 2062) → (+864.5, −7).
    static readonly Vector2 LeftOffsetPx = new Vector2(-864.5f, 7f);
    static readonly Vector2 RightOffsetPx = new Vector2(864.5f, -7f);
    const float PanoramaWidthPx = 5596f, PanoramaHeightPx = 4110f;

    // Parallax (ver ParallaxLayer): 0 = quieto con el nivel, 1 = pegado a la cámara
    static readonly Vector2 Fondo1Factor = new Vector2(0.3f, 0.3f);
    static readonly Vector2 Fondo2Factor = new Vector2(0.75f, 0.75f);

    // Orden de dibujo: piezas jugables −5/−6/−4, sombra −4, pingüino 0
    const int Fondo1LeftOrder = -21;
    const int Fondo1RightOrder = -20;
    const int Fondo2Order = -30;

    [MenuItem("Degelo/Colocar fondos del Nivel 1")]
    private static void Setup()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Fondos del Nivel 1", "Sal del modo Play primero.", "OK");
            return;
        }

        // 1. Importación de los tres PNG como Sprite simple, 100 px por unidad, pivote en el centro, sin reducir
        foreach (string path in new[] { LeftPath, RightPath, FarPath })
        {
            if (!ConfigureImport(path))
            {
                EditorUtility.DisplayDialog("Fondos del Nivel 1", $"No se encuentra {path}.", "OK");
                return;
            }
        }
        Sprite left = AssetDatabase.LoadAssetAtPath<Sprite>(LeftPath);
        Sprite right = AssetDatabase.LoadAssetAtPath<Sprite>(RightPath);
        Sprite far = AssetDatabase.LoadAssetAtPath<Sprite>(FarPath);
        if (left == null || right == null || far == null)
        {
            EditorUtility.DisplayDialog("Fondos del Nivel 1", "No se han podido cargar los sprites de los fondos.", "OK");
            return;
        }

        GameObject root = GameObject.Find(RootName);
        if (root == null)
        {
            EditorUtility.DisplayDialog("Fondos del Nivel 1", $"No se encuentra \"{RootName}\" en la escena abierta.", "OK");
            return;
        }

        // 2. Dónde va el centro de la referencia y cuánto mide un píxel en el mundo
        Vector3 center;
        float worldPerPixel;
        string anchorInfo;
        if (!FindFromPiece2(root, out center, out worldPerPixel))
        {
            center = root.transform.TransformPoint(FallbackLocalCenter);
            worldPerPixel = root.transform.lossyScale.x / BackgroundPixelsPerUnit;
            anchorInfo = "No se encontró la pieza 2 (CAPA JUGABLE/2.png): se ha usado la posición guardada.";
        }
        else anchorInfo = "Alineados con la pieza 2 de la capa jugable.";
        center.z = 0f;
        float baseScale = worldPerPixel * BackgroundPixelsPerUnit;

        // 3. Recorrido de la cámara: todo el nivel + lo que se ve alrededor
        Bounds level = LevelBounds(root);
        CameraFollow follow = Object.FindAnyObjectByType<CameraFollow>();
        Camera cam = Camera.main;
        float halfH = follow != null ? follow.cameraSize + follow.lookDownExtraZoom : (cam != null ? cam.orthographicSize : 3f);
        float aspect = Mathf.Max(16f / 9f, cam != null ? cam.aspect : 0f);
        float halfW = halfH * aspect;
        float extraDown = follow != null ? follow.lookDownDistance : 0f;
        const float margin = 0.5f;

        float distX = Mathf.Max(Mathf.Abs(level.min.x - center.x), Mathf.Abs(level.max.x - center.x));
        float distY = Mathf.Max(Mathf.Abs(level.min.y - extraDown - center.y), Mathf.Abs(level.max.y - center.y));

        // Con factor f, la cámara recorre la capa (1 − f) veces lo que recorre el nivel
        float needX = (1f - Fondo2Factor.x) * distX + halfW + margin;
        float needY = (1f - Fondo2Factor.y) * distY + halfH + margin;
        float haveX = RefWidth * 0.5f * worldPerPixel, haveY = RefHeight * 0.5f * worldPerPixel;
        float grow = Mathf.Max(1f, needX / haveX, needY / haveY);

        // El Fondo1 no se agranda (sus cuevas están dibujadas a juego con la capa jugable); se avisa si deja ver su borde
        float f1NeedX = (1f - Fondo1Factor.x) * distX + halfW;
        float f1NeedY = (1f - Fondo1Factor.y) * distY + halfH;
        bool f1Edges = f1NeedX > PanoramaWidthPx * 0.5f * worldPerPixel || f1NeedY > PanoramaHeightPx * 0.5f * worldPerPixel;

        // 4. Crear los objetos (borrando los de antes)
        foreach (string n in new[] { "Fondo1", "Fondo2" })
        {
            GameObject old = GameObject.Find(n);
            if (old != null) Undo.DestroyObjectImmediate(old);
        }

        GameObject fondo2 = new GameObject("Fondo2");
        Undo.RegisterCreatedObjectUndo(fondo2, "Colocar fondos del Nivel 1");
        SceneManager_MoveToScene(fondo2, root);
        fondo2.transform.position = center;
        fondo2.transform.localScale = new Vector3(baseScale * grow, baseScale * grow, 1f);
        SpriteRenderer sr2 = fondo2.AddComponent<SpriteRenderer>();
        sr2.sprite = far;
        sr2.sortingOrder = Fondo2Order;
        ParallaxLayer p2 = fondo2.AddComponent<ParallaxLayer>();
        p2.factor = Fondo2Factor;

        GameObject fondo1 = new GameObject("Fondo1");
        Undo.RegisterCreatedObjectUndo(fondo1, "Colocar fondos del Nivel 1");
        SceneManager_MoveToScene(fondo1, root);
        fondo1.transform.position = center;
        fondo1.transform.localScale = new Vector3(baseScale, baseScale, 1f);
        ParallaxLayer p1 = fondo1.AddComponent<ParallaxLayer>();
        p1.factor = Fondo1Factor;
        AddChildSprite(fondo1, "Izquierda", left, Fondo1LeftOrder, LeftOffsetPx / BackgroundPixelsPerUnit);
        AddChildSprite(fondo1, "Derecha", right, Fondo1RightOrder, RightOffsetPx / BackgroundPixelsPerUnit);

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = fondo1;

        EditorUtility.DisplayDialog("Fondos del Nivel 1",
            "Hecho. " + anchorInfo + "\n\n" +
            $"Fondo1 (Izquierda orden {Fondo1LeftOrder}, Derecha {Fondo1RightOrder}): parallax {Fondo1Factor.x}.\n" +
            $"Fondo2 (desenfocado, orden {Fondo2Order}): parallax {Fondo2Factor.x}" +
            (grow > 1.001f ? $", agrandado ×{grow:0.00} para que no se vea su borde." : ".") + "\n" +
            (f1Edges ? "\nEn los extremos del nivel puede verse el borde del Fondo1 (detrás sale el Fondo2, sin huecos). Si molesta, baja su Factor en ParallaxLayer.\n" : "") +
            "\nLos factores se cambian en el componente ParallaxLayer de Fondo1 y Fondo2 (también en Play).\n\nGuarda la escena con Ctrl+S.", "OK");
    }

    // Busca la pieza 2 en el nivel y calcula el centro del lienzo de la referencia y el tamaño de un píxel
    private static bool FindFromPiece2(GameObject root, out Vector3 center, out float worldPerPixel)
    {
        center = Vector3.zero; worldPerPixel = 0f;
        TextureImporter imp = AssetImporter.GetAtPath(Piece2Path) as TextureImporter;
        if (imp == null) return false;

        foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null || AssetDatabase.GetAssetPath(sr.sprite) != Piece2Path) continue;

            // Rectángulo del sprite en píxeles del PNG original (Y desde abajo).
            // sprite.rect va en píxeles de la textura importada, que puede estar reducida: se pasa al original.
            int texW, texH;
            imp.GetSourceTextureWidthAndHeight(out texW, out texH);
            float k = sr.sprite.texture != null ? (float)texW / sr.sprite.texture.width : 1f;
            Rect sRect = sr.sprite.rect;
            Rect rect = new Rect(sRect.x * k, sRect.y * k, sRect.width * k, sRect.height * k);

            float ppu = imp.spritePixelsPerUnit;
            worldPerPixel = sr.transform.lossyScale.x / ppu;

            // Centro del sprite en píxeles de la referencia (Y desde abajo)
            float refX = Piece2OffsetInRef.x + rect.center.x;
            float refY = (RefHeight - Piece2OffsetInRef.y - texH) + rect.center.y;
            Vector2 deltaPx = new Vector2(RefWidth * 0.5f - refX, RefHeight * 0.5f - refY);

            center = sr.bounds.center + new Vector3(deltaPx.x * worldPerPixel, deltaPx.y * sr.transform.lossyScale.y / ppu, 0f);
            return true;
        }
        return false;
    }

    // Unión de los dibujos del nivel
    private static Bounds LevelBounds(GameObject root)
    {
        Bounds b = new Bounds(root.transform.position, Vector3.zero);
        bool first = true;
        foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!sr.enabled || sr.sprite == null) continue;
            if (first) { b = sr.bounds; first = false; } else b.Encapsulate(sr.bounds);
        }
        return b;
    }

    private static void AddChildSprite(GameObject parent, string name, Sprite sprite, int order, Vector2 localPosition)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Colocar fondos del Nivel 1");
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
    }

    // Que el objeto nuevo quede en la misma escena que el nivel
    private static void SceneManager_MoveToScene(GameObject go, GameObject sceneObject)
    {
        if (go.scene != sceneObject.scene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, sceneObject.scene);
    }

    private static bool ConfigureImport(string path)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return false;
        }

        bool changed = false;
        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
        if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
        if (!Mathf.Approximately(imp.spritePixelsPerUnit, BackgroundPixelsPerUnit)) { imp.spritePixelsPerUnit = BackgroundPixelsPerUnit; changed = true; }
        if (imp.maxTextureSize != 4096) { imp.maxTextureSize = 4096; changed = true; }
        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
        // Clamp: con Repeat, el filtrado mezcla el borde opuesto y sale una línea fina en los bordes
        if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; changed = true; }
        if (imp.textureCompression != TextureImporterCompression.CompressedHQ) { imp.textureCompression = TextureImporterCompression.CompressedHQ; changed = true; }

        TextureImporterSettings s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        if (s.spriteAlignment != (int)SpriteAlignment.Center || s.spriteMeshType != SpriteMeshType.FullRect)
        {
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spriteMeshType = SpriteMeshType.FullRect;   // rectángulo entero: barato para imágenes grandes
            imp.SetTextureSettings(s);
            changed = true;
        }

        if (changed) imp.SaveAndReimport();
        return true;
    }
}
