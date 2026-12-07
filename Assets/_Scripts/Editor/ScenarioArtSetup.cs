using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor (no va en el juego): coloca el arte del Escenario 1 encima de una plataforma del greybox.
// Uso: seleccionar la plataforma en la Hierarchy → menú Degelo → Encajar Escenario 1 en la plataforma seleccionada.
// La plataforma (y su collider) no se mueve: es el dibujo el que se escala y se coloca para coincidir con ella.
public static class ScenarioArtSetup
{
    const string Folder = "Assets/_Sprites/Escenario1";

    // Las tres capas están en lienzos del mismo tamaño (1920x1080) y ya encajan entre sí,
    // así que comparten tamaño y pivote.
    const string BackgroundFile = "Escenario1_Fondo.png";   // "2 plano": fondo de la cueva (detrás de todo)
    const string PlayableFile = "Escenario1_Jugable.png";    // "plano jugable": la plataforma de hielo
    const string ForegroundFile = "Escenario1_Frente.png";   // "1 plano": siluetas negras (delante del jugador)

    // Medidas en el dibujo, en píxeles contando desde arriba a la izquierda
    const float SurfaceYPixels = 540f;    // altura de la superficie del hielo (donde pisa el pingüino)
    const float TipXPixels = 815f;        // punta derecha de la plataforma de hielo
    const float WallEdgeXPixels = 175f;   // borde de la pared negra a la altura de la plataforma (donde empieza la zona pisable)

    // Tamaño del dibujo: cuántas pantallas de alto ocupa el lienzo entero (1 = la imagen es justo lo que ve la cámara,
    // como en la composición de referencia). Más grande = escenario más grande respecto al pingüino.
    const float ScreensTall = 1f;
    const float CanvasHeightPixels = 1080f;

    // Orden de dibujo (el pingüino está en 0)
    const int BackgroundOrder = -10;
    const int PlayableOrder = -5;
    const int ForegroundOrder = 10;

    const string RootName = "Arte Escenario 1";

    // Parallax del primer plano (se puede cambiar después en el Inspector del objeto "1º plano (frente)")
    static readonly Vector2 ForegroundParallax = new Vector2(-0.3f, -0.3f);

    [MenuItem("Degelo/Encajar Escenario 1 en la plataforma seleccionada")]
    private static void Setup()
    {
        GameObject platform = Selection.activeGameObject;
        Collider2D platformCollider = platform != null ? platform.GetComponent<Collider2D>() : null;
        if (platformCollider == null)
        {
            EditorUtility.DisplayDialog("Escenario 1",
                "Selecciona primero en la Hierarchy la plataforma (debe tener un Collider 2D).", "OK");
            return;
        }

        // ---------- 0. Tamaño: el dibujo entero ocupa ScreensTall pantallas de alto ----------
        // (así el escenario guarda su proporción con el pingüino, como en la composición de referencia)
        float cameraSize = GetCameraSize();
        float pixelsPerUnit = CanvasHeightPixels / (2f * cameraSize * ScreensTall);

        // ---------- 0b. La plataforma se ajusta al hielo dibujado ----------
        // Se mantienen su borde izquierdo (junto a la pared) y su parte de arriba; cambia el ancho.
        Bounds bounds = platformCollider.bounds;
        float newWidth = (TipXPixels - WallEdgeXPixels) / pixelsPerUnit;
        Transform pt = platform.transform;
        Undo.RecordObject(pt, "Ajustar plataforma al arte");
        Vector3 scale = pt.localScale;
        float oldWidth = bounds.size.x;
        scale.x *= newWidth / oldWidth;
        pt.localScale = scale;
        pt.position += new Vector3(bounds.min.x + newWidth * 0.5f - bounds.center.x, 0f, 0f);
        // Borde derecho y parte de arriba de la plataforma, en coordenadas del mundo.
        // Se calcula con las medidas nuevas (en el editor, el collider puede no haberse actualizado todavía).
        Vector3 anchor = new Vector3(bounds.min.x + newWidth, bounds.max.y, 0f);

        // ---------- 1. Importar las tres capas ----------
        Sprite background = ImportSprite($"{Folder}/{BackgroundFile}", pixelsPerUnit);
        Sprite playable = ImportSprite($"{Folder}/{PlayableFile}", pixelsPerUnit);
        Sprite foreground = ImportSprite($"{Folder}/{ForegroundFile}", pixelsPerUnit);
        if (background == null || playable == null || foreground == null) return;

        // ---------- 2. Crear (o rehacer) el objeto del arte ----------
        GameObject old = GameObject.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old);

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Encajar Escenario 1");
        SceneManager_MoveToScene(root, platform);
        root.transform.position = anchor;

        CreateLayer(root.transform, "2º plano (fondo)", background, BackgroundOrder);
        CreateLayer(root.transform, "Plano jogável", playable, PlayableOrder);
        GameObject front = CreateLayer(root.transform, "1º plano (frente)", foreground, ForegroundOrder);
        // Parallax: el primer plano va al revés que la cámara, así parece más cerca
        ParallaxLayer parallax = front.AddComponent<ParallaxLayer>();
        parallax.factor = ForegroundParallax;

        // ---------- 3. Esconder el rectángulo gris (el collider sigue funcionando) ----------
        SpriteRenderer greybox = platform.GetComponent<SpriteRenderer>();
        if (greybox != null)
        {
            Undo.RecordObject(greybox, "Esconder greybox");
            greybox.enabled = false;
        }

        EditorSceneManager.MarkSceneDirty(platform.scene);
        Selection.activeGameObject = root;
        Debug.Log($"Escenario 1 encajado: {pixelsPerUnit:0.#} píxeles por unidad, esquina en {anchor}.");
        EditorUtility.DisplayDialog("Escenario 1", "Hecho. Guarda la escena con Ctrl+S.", "OK");
    }

    // Zoom de la cámara del juego (CameraFollow.cameraSize manda sobre el Size de la cámara)
    private static float GetCameraSize()
    {
        CameraFollow follow = Object.FindAnyObjectByType<CameraFollow>(FindObjectsInactive.Include);
        if (follow != null) return follow.cameraSize;
        if (Camera.main != null && Camera.main.orthographic) return Camera.main.orthographicSize;
        return 3f;
    }

    private static void SceneManager_MoveToScene(GameObject go, GameObject reference)
    {
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, reference.scene);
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

    // Configura una imagen como sprite con el pivote en la punta de la plataforma, a la altura de la superficie
    private static Sprite ImportSprite(string path, float pixelsPerUnit)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            EditorUtility.DisplayDialog("Escenario 1", $"No se encuentra {path}.", "OK");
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
        settings.spritePivot = new Vector2(TipXPixels / width, (height - SurfaceYPixels) / height);
        importer.SetTextureSettings(settings);

        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
