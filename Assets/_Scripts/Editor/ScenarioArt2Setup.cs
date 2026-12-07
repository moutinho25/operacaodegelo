using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor (no va en el juego): coloca el arte de los Escenarios 2 y 3 encima de VARIAS plataformas del greybox.
// A diferencia del Escenario 1, cada dibujo es una sola pieza grande (cueva con techo, pilares, repisas y suelo),
// así que no se encaja a una plataforma: se pone centrado sobre todas las plataformas seleccionadas,
// se esconden sus rectángulos grises (los colliders siguen) y después se mueven las plataformas
// para que coincidan con el hielo dibujado.
// Uso: seleccionar las plataformas en la Hierarchy (Ctrl+clic) → menú Degelo → Colocar Escenario 2 (o 3) sobre las plataformas seleccionadas.
// Cada escenario está en Assets/_Sprites/EscenarioN con dos capas del mismo tamaño que ya encajan entre sí:
//   EscenarioN_Jugable.png (el hielo, plano jugable) y EscenarioN_Frente.png (siluetas negras, delante del jugador).
//   Escenario 2: 1920x2160 (dos pantallas de alto). Escenario 3: 3840x3240 (tres pantallas), montado a partir de
//   sus piezas sueltas según la imagen REFERENCIA.
public static class ScenarioArt2Setup
{
    // Misma escala que el Escenario 1: 1080 píxeles del dibujo = una pantalla de alto.
    const float PixelsPerScreen = 1080f;

    // Orden de dibujo (el pingüino está en 0, su sombra en -4)
    const int PlayableOrder = -5;
    const int ForegroundOrder = 10;

    // Parallax del primer plano (se puede cambiar después en el Inspector del objeto "1º plano (frente)")
    static readonly Vector2 ForegroundParallax = new Vector2(-0.3f, -0.3f);

    [MenuItem("Degelo/Colocar Escenario 2 sobre las plataformas seleccionadas")]
    private static void Setup2() => Setup(2);

    [MenuItem("Degelo/Colocar Escenario 3 sobre las plataformas seleccionadas")]
    private static void Setup3() => Setup(3);

    private static void Setup(int number)
    {
        string title = $"Escenario {number}";
        string folder = $"Assets/_Sprites/Escenario{number}";
        string rootName = $"Arte Escenario {number}";

        GameObject[] selected = Selection.gameObjects;
        Bounds area = new Bounds();
        bool hasArea = false;
        GameObject first = null;

        foreach (GameObject go in selected)
        {
            Collider2D col = go.GetComponent<Collider2D>();
            if (col == null) continue;
            if (!hasArea) { area = col.bounds; hasArea = true; first = go; }
            else area.Encapsulate(col.bounds);
        }

        if (!hasArea)
        {
            EditorUtility.DisplayDialog(title,
                "Selecciona primero en la Hierarchy las plataformas (Ctrl+clic para varias; deben tener un Collider 2D).", "OK");
            return;
        }

        // ---------- 1. Tamaño: igual que el Escenario 1 ----------
        float pixelsPerUnit = PixelsPerScreen / (2f * GetCameraSize());

        Sprite playable = ImportSprite($"{folder}/Escenario{number}_Jugable.png", pixelsPerUnit, title);
        Sprite foreground = ImportSprite($"{folder}/Escenario{number}_Frente.png", pixelsPerUnit, title);
        if (playable == null || foreground == null) return;

        // ---------- 2. Crear (o rehacer) el objeto del arte, centrado sobre las plataformas ----------
        GameObject old = GameObject.Find(rootName);
        if (old != null) Undo.DestroyObjectImmediate(old);

        GameObject root = new GameObject(rootName);
        Undo.RegisterCreatedObjectUndo(root, $"Colocar {title}");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, first.scene);
        root.transform.position = new Vector3(area.center.x, area.center.y, 0f);

        CreateLayer(root.transform, "Plano jogável", playable, PlayableOrder);
        GameObject front = CreateLayer(root.transform, "1º plano (frente)", foreground, ForegroundOrder);
        ParallaxLayer parallax = front.AddComponent<ParallaxLayer>();
        // En el Escenario 3 las siluetas negras tocan la pared de hielo de la derecha: con parallax se separarían
        parallax.factor = number == 3 ? Vector2.zero : ForegroundParallax;

        // El Escenario 3 trae sus propios colliders, medidos sobre el dibujo
        if (number == 3) CreateColliders(root.transform, Scenario3Boxes, playable);

        // ---------- 3. Esconder los rectángulos grises (los colliders siguen funcionando) ----------
        int hidden = 0;
        foreach (GameObject go in selected)
        {
            if (go.GetComponent<Collider2D>() == null) continue;
            SpriteRenderer greybox = go.GetComponent<SpriteRenderer>();
            if (greybox == null) continue;
            Undo.RecordObject(greybox, "Esconder greybox");
            greybox.enabled = false;
            hidden++;
        }

        EditorSceneManager.MarkSceneDirty(first.scene);
        Selection.activeGameObject = root;
        Vector2 size = playable.bounds.size;
        Debug.Log($"{title} colocado: {pixelsPerUnit:0.#} píxeles por unidad, mide {size.x:0.##} × {size.y:0.##} unidades, " +
                  $"centro en {root.transform.position}. Rectángulos grises escondidos: {hidden}.");
        EditorUtility.DisplayDialog(title,
            $"Hecho. El dibujo mide {size.x:0.##} × {size.y:0.##} unidades.\n\n" +
            $"Ahora mueve \"{rootName}\" o las plataformas para que los colliders (líneas verdes) coincidan con el hielo dibujado.\n\n" +
            "Guarda la escena con Ctrl+S.", "OK");
    }

    // ---------------- Colliders del Escenario 3 ----------------
    // Rectángulos medidos sobre Escenario3_Jugable.png (3840x3240), en píxeles desde arriba a la izquierda:
    // nombre, x izquierda, y de arriba, x derecha, y de abajo, ¿mata? (DeathZone en vez de suelo/pared).
    // Las partes de arriba van planas y los lados rectos, para poder pisar y agarrarse sin engancharse.
    private struct Box
    {
        public string name; public float x0, y0, x1, y1; public bool kills;
        public Box(string n, float a, float b, float c, float d, bool k = false) { name = n; x0 = a; y0 = b; x1 = c; y1 = d; kills = k; }
    }

    private static readonly Box[] Scenario3Boxes =
    {
        new Box("Repisa pilar izquierdo",       1260,  692, 1845, 1000),
        new Box("Pilar izquierdo",              1640, 1000, 1848, 1840),
        new Box("Pie pilar izquierdo",          1640, 1840, 2040, 1960),
        new Box("Plataforma central",           2375,  722, 3025,  880),
        new Box("Pilar central",                2375,  880, 2625, 2215),
        new Box("Pinchos pilar central",        2628, 1000, 2740, 2150, true),
        new Box("Pared derecha",                3445,  560, 3700, 2780),
        new Box("Repisa derecha",               3230, 2775, 3700, 2880),
        new Box("Pinchos repisa derecha",       3320, 2565, 3442, 2770, true),
    };

    [MenuItem("Degelo/Rehacer colliders del Escenario 3")]
    private static void RebuildColliders3()
    {
        GameObject root = GameObject.Find("Arte Escenario 3");
        Transform playable = root != null ? root.transform.Find("Plano jogável") : null;
        SpriteRenderer sr = playable != null ? playable.GetComponent<SpriteRenderer>() : null;
        if (sr == null || sr.sprite == null)
        {
            EditorUtility.DisplayDialog("Escenario 3",
                "No encuentro \"Arte Escenario 3\" con su \"Plano jogável\". Colócalo primero con Degelo → Colocar Escenario 3.", "OK");
            return;
        }

        // Las siluetas sin parallax (tocan la pared de la derecha)
        Transform front = root.transform.Find("1º plano (frente)");
        ParallaxLayer parallax = front != null ? front.GetComponent<ParallaxLayer>() : null;
        if (parallax != null) { Undo.RecordObject(parallax, "Parallax"); parallax.factor = Vector2.zero; }

        CreateColliders(root.transform, Scenario3Boxes, sr.sprite);
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorUtility.DisplayDialog("Escenario 3",
            "Colliders creados dentro de \"Arte Escenario 3/Colliders\".\n\n" +
            "Si cambias la Scale de \"Arte Escenario 3\", el dibujo y los colliders crecen juntos.\n\nGuarda con Ctrl+S.", "OK");
    }

    // Crea (o rehace) el hijo "Colliders" con un BoxCollider2D por rectángulo, colocado sobre el dibujo
    private static void CreateColliders(Transform root, Box[] boxes, Sprite sprite)
    {
        Transform old = root.Find("Colliders");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject parent = new GameObject("Colliders");
        Undo.RegisterCreatedObjectUndo(parent, "Crear colliders");
        parent.transform.SetParent(root, false);

        // Capa que el jugador usa para el suelo y las paredes (PlayerController.solidLayers)
        int solidLayer = LayerMask.NameToLayer("Escenario");
        if (solidLayer < 0)
        {
            solidLayer = 0;
            Debug.LogWarning("No existe la capa \"Escenario\": los colliders se quedan en Default. Revisa Solid Layers en el PlayerController.");
        }

        float ppu = sprite.pixelsPerUnit;
        float w = sprite.rect.width, h = sprite.rect.height;   // el pivote del dibujo está en el centro

        foreach (Box b in boxes)
        {
            GameObject go = new GameObject(b.name);
            Undo.RegisterCreatedObjectUndo(go, "Crear collider");
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = new Vector3(((b.x0 + b.x1) * 0.5f - w * 0.5f) / ppu,
                                                     (h * 0.5f - (b.y0 + b.y1) * 0.5f) / ppu, 0f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2((b.x1 - b.x0) / ppu, (b.y1 - b.y0) / ppu);

            if (b.kills)
            {
                // Las zonas mortales van en Default: si estuvieran en "Escenario" el jugador las tomaría por suelo o pared
                go.layer = 0;
                col.isTrigger = true;
                go.AddComponent<DeathZone>();
            }
            else
            {
                go.layer = solidLayer;
            }
        }
    }

    // Zoom de la cámara del juego (CameraFollow.cameraSize manda sobre el Size de la cámara)
    private static float GetCameraSize()
    {
        CameraFollow follow = Object.FindAnyObjectByType<CameraFollow>(FindObjectsInactive.Include);
        if (follow != null) return follow.cameraSize;
        if (Camera.main != null && Camera.main.orthographic) return Camera.main.orthographicSize;
        return 3f;
    }

    private static GameObject CreateLayer(Transform parent, string name, Sprite sprite, int order)
    {
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Crear capa");
        go.transform.SetParent(parent, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return go;
    }

    // Configura una imagen como sprite con el pivote en el centro
    private static Sprite ImportSprite(string path, float pixelsPerUnit, string title)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            EditorUtility.DisplayDialog(title, $"No se encuentra {path}.", "OK");
            return null;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        // Los lienzos pasan de 2048: con el máximo por defecto Unity los reduciría y se verían borrosos
        importer.maxTextureSize = 4096;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);

        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
